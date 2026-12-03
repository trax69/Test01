using RabbitMessageMigration.Core.Messaging;
using RabbitMQ.Client;

namespace RabbitMessageMigration.RabbitMq;

public sealed class RabbitQueueDestination : IMessageDestination
{
    private readonly IConnection _connection;

    public RabbitQueueDestination(IConnection connection)
    {
        _connection = connection;
    }

    public async Task SendMessageAsync(string queueName, ReceivedMessage message, CancellationToken cancellationToken)
    {
        // Confirmaciones activadas pero sin seguimiento automático, porque el seguimiento añade una cabecera al mensaje.
        await using var channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: false),
            cancellationToken);
        var confirmation = new PublishConfirmation(channel, queueName);

        await channel.BasicPublishAsync(
            "", queueName, mandatory: true, RabbitMessageMapper.ToBasicProperties(message.Properties), message.Body, cancellationToken);

        await confirmation.WaitAsync(cancellationToken);
    }
}