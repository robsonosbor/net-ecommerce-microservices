namespace SalesService.Application.Services.Events;

/// <summary>
/// Interface para publicar mensagens em RabbitMQ.
/// </summary>
public interface IMessagePublisher
{
    Task PublishAsync<T>(string exchangeName, string routingKey, T message) where T : class;
}
