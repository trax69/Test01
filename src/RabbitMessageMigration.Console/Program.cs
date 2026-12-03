using RabbitMessageMigration.Console;
using RabbitMessageMigration.Core.Configuration;
using RabbitMessageMigration.Core.Moving;
using RabbitMessageMigration.Core.Reporting;
using RabbitMessageMigration.RabbitMq;

using var cancellation = new CancellationTokenSource();

var app = new ConsoleMigrationApp(Console.In, Console.Out, MigrateAsync);
return await app.RunAsync(cancellation.Token);

async Task<MigrationReport> MigrateAsync(MigrationRequest request, CancellationToken cancellationToken)
{
    // Ctrl+C solo se intercepta a partir de aquí: durante las preguntas cierra el programa como siempre.
    Console.CancelKeyPress += (_, args) =>
    {
        args.Cancel = true;
        cancellation.Cancel();
    };

    await using var sourceConnection = await RabbitConnector.ConnectAsync(request.Source, cancellationToken);
    await using var destinationConnection = await RabbitConnector.ConnectAsync(request.Destination, cancellationToken);
    await using var source = new RabbitQueueSource(sourceConnection);

    var coordinator = new MigrationCoordinator(source, new RabbitQueueDestination(destinationConnection));
    return await coordinator.MigrateQueuesAsync(request.Queues, cancellationToken);
}