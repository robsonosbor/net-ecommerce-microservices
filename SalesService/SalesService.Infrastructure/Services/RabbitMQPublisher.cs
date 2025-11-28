using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SalesService.Application.Services.Events;

namespace SalesService.Infrastructure.Services;

/// <summary>
/// Implementação de publicador de mensagens usando RabbitMQ com tratamento robusto de exceções.
/// Suporta modo degradado se RabbitMQ não estiver disponível.
/// </summary>
public class RabbitMQPublisher : IMessagePublisher, IDisposable
{
    private readonly IConnection? _connection;
    private readonly IModel? _channel;
    private readonly ILogger<RabbitMQPublisher> _logger;
    private readonly bool _isConnected;

    public RabbitMQPublisher(ILogger<RabbitMQPublisher> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _isConnected = false;

        var factory = new ConnectionFactory()
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
            Port = int.Parse(Environment.GetEnvironmentVariable("RABBITMQ_PORT") ?? "5672"),
            UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "guest",
            Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest"
        };

        try
        {
            _logger.LogInformation(
                "Conectando ao RabbitMQ em {Host}:{Port}",
                factory.HostName,
                factory.Port);

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            _isConnected = true;

            _logger.LogInformation(
                "Conexão RabbitMQ estabelecida com sucesso. " +
                "Host: {Host}, Port: {Port}",
                factory.HostName,
                factory.Port);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Falha ao conectar ao RabbitMQ em {Host}:{Port}. " +
                "Continuando em modo degradado (sem publicação de eventos). " +
                "Mensagem: {ErrorMessage}",
                factory.HostName,
                factory.Port,
                ex.Message);
            
            _connection = null;
            _channel = null;
            _isConnected = false;
        }
    }

    public Task PublishAsync<T>(string exchangeName, string routingKey, T message) where T : class
    {
        if (string.IsNullOrWhiteSpace(exchangeName))
        {
            _logger.LogWarning("Nome do exchange é nulo ou vazio");
            return Task.CompletedTask;
        }

        if (string.IsNullOrWhiteSpace(routingKey))
        {
            _logger.LogWarning("Routing key é nulo ou vazio");
            return Task.CompletedTask;
        }

        try
        {
            if (_channel == null || _connection == null || !_isConnected)
            {
                _logger.LogWarning(
                    "RabbitMQ não está disponível. " +
                    "Evento não foi publicado. " +
                    "Exchange: {ExchangeName}, RoutingKey: {RoutingKey}, " +
                    "MessageType: {MessageType}",
                    exchangeName,
                    routingKey,
                    typeof(T).Name);
                
                return Task.CompletedTask;
            }

            // Declarar o exchange (fanout para broadcast)
            _logger.LogDebug(
                "Declarando exchange: {ExchangeName} (tipo: Fanout)",
                exchangeName);
            
            _channel.ExchangeDeclare(
                exchangeName,
                ExchangeType.Fanout,
                durable: true,
                autoDelete: false);

            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = _channel.CreateBasicProperties();
            properties.ContentType = "application/json";
            properties.Persistent = true;
            properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            _channel.BasicPublish(
                exchange: exchangeName,
                routingKey: routingKey,
                basicProperties: properties,
                body: body);

            _logger.LogInformation(
                "Mensagem publicada com sucesso. " +
                "Exchange: {ExchangeName}, RoutingKey: {RoutingKey}, " +
                "MessageType: {MessageType}, Size: {MessageSize} bytes",
                exchangeName,
                routingKey,
                typeof(T).Name,
                body.Length);

            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Erro ao publicar mensagem. " +
                "Exchange: {ExchangeName}, RoutingKey: {RoutingKey}, " +
                "MessageType: {MessageType}. " +
                "Continuando com modo degradado. " +
                "Detalhe do erro: {ErrorMessage}",
                exchangeName,
                routingKey,
                typeof(T).Name,
                ex.Message);

            return Task.CompletedTask;
        }
    }

    public void Dispose()
    {
        try
        {
            if (_channel != null)
            {
                _logger.LogInformation("Fechando canal RabbitMQ");
                _channel.Close();
                _channel.Dispose();
            }

            if (_connection != null)
            {
                _logger.LogInformation("Fechando conexão RabbitMQ");
                _connection.Close();
                _connection.Dispose();
            }

            _logger.LogInformation("Recursos RabbitMQ liberados com sucesso");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Erro ao liberar recursos RabbitMQ: {ErrorMessage}",
                ex.Message);
        }
    }
}
