using RabbitMessageMigration.Core.Configuration;

namespace RabbitMessageMigration.Console.Input;

public sealed class ConsoleMoveRequestReader
{
    private readonly TextReader _input;

    public ConsoleMoveRequestReader(TextReader input)
    {
        _input = input;
    }

    public MigrationRequest Read()
    {
        var source = ReadSettings();
        var destination = ReadSettings();
        var queues = _input.ReadLine()!.Split(',');

        return new MigrationRequest(source, destination, queues);
    }

    private RabbitSettings ReadSettings()
    {
        var host = _input.ReadLine()!;
        var port = int.Parse(_input.ReadLine()!);
        var username = _input.ReadLine()!;
        var password = _input.ReadLine()!;
        var vhost = _input.ReadLine()!;

        return new RabbitSettings(host, port, username, password, vhost);
    }
}