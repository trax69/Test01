using RabbitMessageMigration.Core.Configuration;
using RabbitMessageMigration.Core.Reporting;

namespace RabbitMessageMigration.Console.Tests;

public class ConsoleMigrationAppTests
{
    private static StringReader ValidInput() => new(string.Join(Environment.NewLine,
        "origen.local", "5672", "usuario1", "clave1", "/",
        "destino.local", "5673", "usuario2", "clave2", "vhost2",
        "pedidos,facturas"));

    // Cuando la migración termina sin errores, entonces se migra la petición leída, se imprime el informe y se devuelve 0.
    [Fact]
    public async Task When_migration_succeeds_should_print_the_report_and_return_zero()
    {
        // Arrange
        var output = new StringWriter();
        MigrationRequest? migrated = null;
        var app = new ConsoleMigrationApp(ValidInput(), output, (request, _) =>
        {
            migrated = request;
            return Task.FromResult(new MigrationReport([new QueueMigrationEntry("pedidos", new QueueMigrationResult(3))]));
        });

        // Act
        var exitCode = await app.RunAsync(CancellationToken.None);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.NotNull(migrated);
        Assert.Equal(new[] { "pedidos", "facturas" }, migrated.Queues);
        Assert.Contains("pedidos: 3 mensajes migrados", output.ToString());
    }

    // Cuando alguna cola termina con error, entonces se imprime el informe y se devuelve 1.
    [Fact]
    public async Task When_a_queue_fails_should_print_the_report_and_return_one()
    {
        // Arrange
        var output = new StringWriter();
        var report = new MigrationReport(
        [
            new QueueMigrationEntry("pedidos", new QueueMigrationResult(3)),
            new QueueMigrationEntry("facturas", new QueueMigrationResult(0, new InvalidOperationException("fallo")))
        ]);
        var app = new ConsoleMigrationApp(ValidInput(), output, (_, _) => Task.FromResult(report));

        // Act
        var exitCode = await app.RunAsync(CancellationToken.None);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: fallo", output.ToString());
    }
}