using RabbitMessageMigration.Core.Configuration;

namespace RabbitMessageMigration.Console.Input;

public sealed class ConsoleMoveRequestReader
{
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public ConsoleMoveRequestReader(TextReader input, TextWriter output)
    {
        _input = input;
        _output = output;
    }

    public MigrationRequest Read()
    {
        var source = ReadSettings("Origen");
        var destination = ReadSettings("Destino");
        var queues = Ask("Colas (separadas por comas): ").Split(',', StringSplitOptions.TrimEntries);

        return new MigrationRequest(source, destination, queues);
    }

    private RabbitSettings ReadSettings(string side)
    {
        var host = Ask($"{side} - Host: ");
        var port = AskPort(side);
        var username = Ask($"{side} - Usuario: ");
        var password = Ask($"{side} - Contraseña: ");
        var vhost = Ask($"{side} - Vhost (vacío = /): ");

        return new RabbitSettings(host, port, username, password, vhost);
    }

    private string Ask(string prompt)
    {
        _output.Write(prompt);
        return _input.ReadLine()
            ?? throw new EndOfStreamException("La entrada terminó antes de completar la petición.");
    }

    private int AskPort(string side)
    {
        while (true)
        {
            var answer = Ask($"{side} - Puerto: ");
            if (int.TryParse(answer, out var port) && port is >= RabbitSettings.MinPort and <= RabbitSettings.MaxPort)
            {
                return port;
            }

            _output.WriteLine($"El puerto debe ser un número entre {RabbitSettings.MinPort} y {RabbitSettings.MaxPort}.");
        }
    }
}