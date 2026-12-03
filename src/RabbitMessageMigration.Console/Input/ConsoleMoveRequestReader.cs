using RabbitMessageMigration.Core.Configuration;

namespace RabbitMessageMigration.Console.Input;

public sealed class ConsoleMoveRequestReader
{
    private readonly TextReader _input;
    private readonly TextWriter _output;
    private const string QueuesParameterName = "queues";

    public ConsoleMoveRequestReader(TextReader input, TextWriter output)
    {
        _input = input;
        _output = output;
    }

    public MigrationRequest Read()
    {
        var source = ReadSettings("Origen");
        var destination = ReadSettings("Destino");

        return AskRequest(source, destination);
    }

    private MigrationRequest AskRequest(RabbitSettings source, RabbitSettings destination)
    {
        while (true)
        {
            var queues = Ask("Colas (separadas por comas): ").Split(',', StringSplitOptions.TrimEntries);
            try
            {
                return new MigrationRequest(source, destination, queues);
            }
            catch (ArgumentException ex) when (ex.ParamName == QueuesParameterName)
            {
                _output.WriteLine("Escribe al menos una cola, sin nombres vacíos ni repetidos.");
            }
        }
    }

    private RabbitSettings ReadSettings(string side)
    {
        var host = AskRequired($"{side} - Host: ", "El host es obligatorio.");
        var port = AskPort(side);
        var username = AskRequired($"{side} - Usuario: ", "El usuario es obligatorio.");
        var password = AskRequired($"{side} - Contraseña: ", "La contraseña es obligatoria.");
        var vhost = AskUntil(
            $"{side} - Vhost (vacío = /): ",
            IsValidVhost,
            "El vhost no puede ser solo espacios; déjalo vacío para usar /.");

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

    private string AskUntil(string prompt, Func<string, bool> isValid, string warning)
    {
        while (true)
        {
            var answer = Ask(prompt);
            if (isValid(answer))
            {
                return answer;
            }

            _output.WriteLine(warning);
        }
    }

    private string AskRequired(string prompt, string warning)
    {
        return AskUntil(prompt, answer => !string.IsNullOrWhiteSpace(answer), warning);
    }

    private static bool IsValidVhost(string answer)
    {
        return answer.Length == 0 || !string.IsNullOrWhiteSpace(answer);
    }
}