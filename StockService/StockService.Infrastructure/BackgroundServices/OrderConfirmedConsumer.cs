using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using SharedEvents;
using StockService.Application.Interfaces;

namespace StockService.Infrastructure.BackgroundServices;

// Tipo local para desserializar o evento recebido (evita dependência externa)
internal class OrderConfirmedEvent
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Eventos publicados pelo StockService
internal class StockUpdatedEvent
{
    public Guid ProductId { get; set; }
    public int NewQuantity { get; set; }
    public int QuantityReduced { get; set; }
    public Guid OrderId { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

internal class InsufficientStockEvent
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public int RequestedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class OrderConfirmedConsumer : BackgroundService, IDisposable
{
    private readonly ILogger<OrderConfirmedConsumer> _logger;
    private readonly IServiceProvider _serviceProvider;

    private IConnection? _connection;
    private IModel? _channel;

    public OrderConfirmedConsumer(ILogger<OrderConfirmedConsumer> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.Run(async () =>
    {
            try
            {
                await InitializeConsumerAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao inicializar consumer OrderConfirmed. Continuando...");
                // Esperar antes de tentar reconectar
                try
                {
                    await Task.Delay(5000, stoppingToken);
                }
                catch (TaskCanceledException) { }
            }
        }, stoppingToken);
    }

    private Task InitializeConsumerAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory()
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
            Port = int.Parse(Environment.GetEnvironmentVariable("RABBITMQ_PORT") ?? "5672"),
            UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "guest",
            Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest"
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        var exchange = "orders.exchange";
        var queueName = "stock-service-orders";

        _channel.ExchangeDeclare(exchange, ExchangeType.Fanout, durable: true, autoDelete: false);
        _channel.QueueDeclare(queueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
        _channel.QueueBind(queueName, exchange, string.Empty);

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (sender, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var evt = JsonSerializer.Deserialize<SharedEvents.OrderConfirmedEvent>(json);
                if (evt == null)
                {
                    _logger.LogWarning("Evento OrderConfirmed inválido recebido.");
                    _channel.BasicAck(ea.DeliveryTag, false);
                    return;
                }

                // Criar um novo scope para acessar o repositório Scoped
                using (var scope = _serviceProvider.CreateScope())
                {
                    var repo = scope.ServiceProvider.GetRequiredService<IProductRepository>();

                    var product = await repo.GetByIdAsync(evt.ProductId);
                    if (product == null)
                    {
                        _logger.LogWarning("Produto não encontrado para OrderConfirmed: {ProductId}", evt.ProductId);
                        _channel.BasicAck(ea.DeliveryTag, false);
                        return;
                    }

                    if (product.Quantity >= evt.Quantity)
                    {
                        product.Quantity -= evt.Quantity;
                        await repo.SaveChangesAsync();
                        _logger.LogInformation("Estoque reduzido: {ProductId} - nova quantidade {Quantity}", product.Id, product.Quantity);

                        // Publicar StockUpdatedEvent
                        var stockEvt = new SharedEvents.StockUpdatedEvent
                        {
                            ProductId = product.Id,
                            NewQuantity = product.Quantity,
                            QuantityReduced = evt.Quantity,
                            OrderId = evt.OrderId,
                            UpdatedAt = DateTime.UtcNow
                        };

                        var stockExchange = "stock.exchange";
                        _channel.ExchangeDeclare(stockExchange, ExchangeType.Fanout, durable: true, autoDelete: false);
                        var stockJson = JsonSerializer.Serialize(stockEvt);
                        var stockBody = Encoding.UTF8.GetBytes(stockJson);
                        var stockProps = _channel.CreateBasicProperties();
                        stockProps.ContentType = "application/json";
                        stockProps.Persistent = true;
                        _channel.BasicPublish(exchange: stockExchange, routingKey: string.Empty, basicProperties: stockProps, body: stockBody);
                    }
                    else
                    {
                        _logger.LogWarning("Estoque insuficiente para {ProductId}. Requisitado {Req}, Disponível {Avail}", product.Id, evt.Quantity, product.Quantity);

                        // Publicar InsufficientStockEvent
                        var insuff = new SharedEvents.InsufficientStockEvent
                        {
                            OrderId = evt.OrderId,
                            ProductId = product.Id,
                            RequestedQuantity = evt.Quantity,
                            AvailableQuantity = product.Quantity,
                            CreatedAt = DateTime.UtcNow
                        };

                        var insuffExchange = "stock.exchange";
                        _channel.ExchangeDeclare(insuffExchange, ExchangeType.Fanout, durable: true, autoDelete: false);
                        var insuffJson = JsonSerializer.Serialize(insuff);
                        var insuffBody = Encoding.UTF8.GetBytes(insuffJson);
                        var insuffProps = _channel.CreateBasicProperties();
                        insuffProps.ContentType = "application/json";
                        insuffProps.Persistent = true;
                        _channel.BasicPublish(exchange: insuffExchange, routingKey: string.Empty, basicProperties: insuffProps, body: insuffBody);
                    }
                }

                _channel.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar mensagem OrderConfirmed");
            }
        };

        _channel.BasicConsume(queue: queueName, autoAck: false, consumer: consumer);

        // Mantém o serviço rodando até o cancelamento
        return Task.Run(async () =>
        {
            try
            {
                await Task.Delay(-1, stoppingToken);
            }
            catch (TaskCanceledException) { }
        }, stoppingToken);
    }

    public override void Dispose()
    {
        try
        {
            _channel?.Close();
            _connection?.Close();
        }
        catch { }

        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
