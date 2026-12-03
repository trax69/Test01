using RabbitMessageMigration.Console.Input;
using RabbitMessageMigration.Console.Output;
using RabbitMessageMigration.Core.Configuration;
using RabbitMessageMigration.Core.Reporting;

namespace RabbitMessageMigration.Console;

public sealed class ConsoleMigrationApp
{
    private const int SuccessExitCode = 0;
    private const int FailureExitCode = 1;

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
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _output.WriteLine($"Error: {ex.Message}");
            return FailureExitCode;
        }
    }
}