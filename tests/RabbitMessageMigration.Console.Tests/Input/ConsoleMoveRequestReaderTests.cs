using RabbitMessageMigration.Console.Input;

namespace RabbitMessageMigration.Console.Tests.Input;

public class ConsoleMoveRequestReaderTests
{
    // Cuando el usuario responde a todas las preguntas, entonces se construye la petición con esos datos.
    [Fact]
    public void When_all_answers_are_valid_should_build_the_request()
    {
        // Arrange
        var input = new StringReader(string.Join(Environment.NewLine,
            "origen.local", "5672", "usuario1", "clave1", "/",
            "destino.local", "5673", "usuario2", "clave2", "vhost2",
            "pedidos,facturas"));
        var reader = new ConsoleMoveRequestReader(input);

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
}