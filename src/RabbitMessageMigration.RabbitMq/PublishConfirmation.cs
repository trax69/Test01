using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace RabbitMessageMigration.RabbitMq;

// Resultado de una publicación: RabbitMQ la confirma, la devuelve, la rechaza o cierra el canal.
// Solo cuenta lo primero que ocurre.
internal sealed class PublishConfirmation
{
    private readonly TaskCompletionSource _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly string _queueName;

    public PublishConfirmation(IChannel channel, string queueName)
    {
        _queueName = queueName;
        channel.BasicAcksAsync += OnConfirmed;
        channel.BasicReturnAsync += OnReturned;
        channel.BasicNacksAsync += OnRejected;
        channel.ChannelShutdownAsync += OnChannelClosed;
    }

    public Task WaitAsync(CancellationToken cancellationToken)
    {
        return _result.Task.WaitAsync(cancellationToken);
    }

    private Task OnConfirmed(object sender, BasicAckEventArgs args)
    {
        _result.TrySetResult();
        return Task.CompletedTask;
    }

    // Un mensaje que no se puede enrutar se devuelve antes de confirmarse, así que gana la devolución.
    private Task OnReturned(object sender, BasicReturnEventArgs args)
    {
        return Fail($"RabbitMQ devolvió el mensaje de la cola '{_queueName}': {args.ReplyCode} {args.ReplyText}.");
    }

    private Task OnRejected(object sender, BasicNackEventArgs args)
    {
        return Fail($"RabbitMQ rechazó el mensaje de la cola '{_queueName}'.");
    }

    // Si el canal o la conexión se cierran, la confirmación ya no llegará.
    private Task OnChannelClosed(object sender, ShutdownEventArgs args)
    {
        return Fail($"RabbitMQ cerró el canal sin confirmar el mensaje de la cola '{_queueName}': {args.ReplyCode} {args.ReplyText}.");
    }

    private Task Fail(string reason)
    {
        _result.TrySetException(new InvalidOperationException(reason));
        return Task.CompletedTask;
    }
}
