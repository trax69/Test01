using RabbitMessageMigration.Core.Reporting;

namespace RabbitMessageMigration.Console.Output;

public sealed class ConsolePrinter
{
    private readonly TextWriter _output;

    public ConsolePrinter(TextWriter output)
    {
        _output = output;
    }

    public void Print(MigrationReport report)
    {
        foreach (var entry in report.Results)
        {
            _output.WriteLine($"{entry.QueueName}: {entry.Result.MigratedMessages} mensajes migrados");
            if (entry.Result.Error is not null)
            {
                PrintError(entry.Result.Error);
            }
        }

        PrintSummary(report);
    }

    private void PrintError(Exception error)
    {
        if (error is AggregateException aggregate)
        {
            foreach (var innerError in aggregate.InnerExceptions)
            {
                PrintError(innerError);
            }

            return;
        }

        _output.WriteLine($"  Error: {error.Message}");
    }

    private void PrintSummary(MigrationReport report)
    {
        var succeededQueues = report.Results.Count(entry => entry.Result.IsSuccess);
        var failedQueues = report.Results.Count - succeededQueues;
        var migratedMessages = report.Results.Sum(entry => entry.Result.MigratedMessages);

        _output.WriteLine(
            $"Resumen: colas correctas: {succeededQueues}, colas con error: {failedQueues}, mensajes migrados: {migratedMessages}");
    }
}