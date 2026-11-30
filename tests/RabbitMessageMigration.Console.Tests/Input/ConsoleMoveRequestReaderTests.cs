using System.Text.RegularExpressions;
using RabbitMessageMigration.Console.Input;

namespace RabbitMessageMigration.Console.Tests.Input;

public class ConsoleMoveRequestReaderTests
{
    private static StringReader ValidInput() => new(string.Join(Environment.NewLine,
        "origen.local", "5672", "usuario1", "clave1", "/",
        "destino.local", "5673", "usuario2", "clave2", "vhost2",
        "pedidos,facturas"));

    // Cuando el usuario responde a todas las preguntas, entonces se construye la petición con esos datos.
    [Fact]
    public void When_all_answers_are_valid_should_build_the_request()
    {
        // Arrange
        var reader = new ConsoleMoveRequestReader(ValidInput(), new StringWriter());

        // Act
        var request = reader.Read();

        // Assert
        Assert.Equal("origen.local", request.Source.Host);
        Assert.Equal(5672, request.Source.Port);
        Assert.Equal("usuario1", request.Source.Username);
        Assert.Equal("clave1", request.Source.Password);
        Assert.Equal("/", request.Source.Vhost);
        Assert.Equal("destino.local", request.Destination.Host);
        Assert.Equal(5673, request.Destination.Port);
        Assert.Equal("usuario2", request.Destination.Username);
        Assert.Equal("clave2", request.Destination.Password);
        Assert.Equal("vhost2", request.Destination.Vhost);
        Assert.Equal(new[] { "pedidos", "facturas" }, request.Queues);
    }

    // Cuando se leen los datos, entonces se pregunta por cada uno indicando si es de origen o de destino.
    [Fact]
    public void Should_prompt_for_each_answer_naming_source_and_destination_in_order()
    {
        // Arrange
        var output = new StringWriter();
        var reader = new ConsoleMoveRequestReader(ValidInput(), output);

        // Act
        reader.Read();

        // Assert
        var text = output.ToString();
        Assert.Equal(5, Regex.Count(text, "Origen"));
        Assert.Equal(5, Regex.Count(text, "Destino"));
        Assert.Equal(1, Regex.Count(text, "Colas"));
        Assert.True(text.LastIndexOf("Origen") < text.IndexOf("Destino"));
        Assert.True(text.LastIndexOf("Destino") < text.IndexOf("Colas"));
    }
}