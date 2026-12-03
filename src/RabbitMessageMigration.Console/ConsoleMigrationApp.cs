using RabbitMessageMigration.Console.Input;
using RabbitMessageMigration.Console.Output;
using RabbitMessageMigration.Core.Configuration;
using RabbitMessageMigration.Core.Reporting;

namespace RabbitMessageMigration.Console;

public sealed class ConsoleMigrationApp
{
    private const int SuccessExitCode = 0;
    private const int FailureExitCode = 1;
    private const int CancelledExitCode = 2;

    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly Func<MigrationRequest, CancellationToken, Task<MigrationReport>> _migrate;

    public ConsoleMigrationApp(
        TextReader input,
        TextWriter output,
        Func<MigrationRequest, CancellationToken, Task<MigrationReport>> migrate)
    {
        _input = input;
        _output = output;
        _migrate = migrate;
    }

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            var request = new ConsoleMoveRequestReader(_input, _output).Read();
            var report = await _migrate(request, cancellationToken);
            new ConsolePrinter(_output).Print(report);

            return report.Results.All(entry => entry.Result.IsSuccess) ? SuccessExitCode : FailureExitCode;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _output.WriteLine("Migración cancelada. Los mensajes ya movidos siguen en el destino.");
            return CancelledExitCode;
        }
        catch (Exception ex)
        {
            _output.WriteLine($"Error: {ex.Message}");
            return FailureExitCode;
        }
    }
}