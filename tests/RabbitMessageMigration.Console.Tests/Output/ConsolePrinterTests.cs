using RabbitMessageMigration.Console.Output;
using RabbitMessageMigration.Core.Reporting;

namespace RabbitMessageMigration.Console.Tests.Output;

public class ConsolePrinterTests
{
    // Cuando una cola se migra bien, entonces se muestra su nombre y los mensajes migrados.
    [Fact]
    public void When_queue_succeeds_should_print_name_and_migrated_count()
    {
        // Arrange
        var report = new MigrationReport([new QueueMigrationEntry("pedidos", new QueueMigrationResult(3))]);
        var output = new StringWriter();
        var printer = new ConsolePrinter(output);

        // Act
        printer.Print(report);

        // Assert
        var text = output.ToString();
        Assert.Contains("pedidos", text);
        Assert.Contains("3", text);
    }

    // Cuando una cola falla, entonces se muestra su nombre, los mensajes migrados y el mensaje del error.
    [Fact]
    public void When_queue_fails_should_print_name_migrated_count_and_error_message()
    {
        // Arrange
        var error = new InvalidOperationException("destino no disponible");
        var report = new MigrationReport([new QueueMigrationEntry("pedidos", new QueueMigrationResult(2, error))]);
        var output = new StringWriter();
        var printer = new ConsolePrinter(output);

        // Act
        printer.Print(report);

        // Assert
        var text = output.ToString();
        Assert.Contains("pedidos", text);
        Assert.Contains("2", text);
        Assert.Contains("destino no disponible", text);
    }

    // Cuando el error es un AggregateException, entonces se muestra cada error interno en su propia línea.
    [Fact]
    public void When_error_is_aggregate_should_print_each_inner_error_on_its_own_line()
    {
        // Arrange
        var error = new AggregateException(
            new InvalidOperationException("fallo destino"),
            new InvalidOperationException("fallo devolución"));
        var report = new MigrationReport([new QueueMigrationEntry("pedidos", new QueueMigrationResult(2, error))]);
        var output = new StringWriter();
        var printer = new ConsolePrinter(output);

        // Act
        printer.Print(report);

        // Assert
        var text = output.ToString();
        var lines = text.Split(Environment.NewLine);
        Assert.Contains(lines, line => line.Contains("fallo destino"));
        Assert.Contains(lines, line => line.Contains("fallo devolución"));
        Assert.DoesNotContain("One or more errors occurred", text);
    }

    // Cuando hay colas correctas y con error, entonces la última línea resume los totales.
    [Fact]
    public void Should_print_a_summary_with_succeeded_failed_and_total_migrated()
    {
        // Arrange
        var report = new MigrationReport(
        [
            new QueueMigrationEntry("queue1", new QueueMigrationResult(3)),
        new QueueMigrationEntry("queue2", new QueueMigrationResult(4)),
        new QueueMigrationEntry("queue3", new QueueMigrationResult(1, new InvalidOperationException("fallo")))
        ]);
        var output = new StringWriter();
        var printer = new ConsolePrinter(output);

        // Act
        printer.Print(report);

        // Assert
        var lastLine = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Last();
        Assert.Equal("Resumen: colas correctas: 2, colas con error: 1, mensajes migrados: 8", lastLine);
    }
}