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
}