using System.Text.RegularExpressions;
using RabbitMessageMigration.Console.Input;

namespace RabbitMessageMigration.Console.Tests.Input;

public class ConsoleMoveRequestReaderTests
{
    private static StringReader ValidInput(string queues = "pedidos,facturas") => new(string.Join(Environment.NewLine,
        "origen.local", "5672", "usuario1", "clave1", "/",
        "destino.local", "5673", "usuario2", "clave2", "vhost2",
        queues));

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

    // Cuando las colas se escriben con espacios alrededor de las comas, entonces se ignoran esos espacios.
    [Fact]
    public void When_queues_have_spaces_around_commas_should_trim_them()
    {
        // Arrange
        var reader = new ConsoleMoveRequestReader(ValidInput("  pedidos , facturas  "), new StringWriter());

        // Act
        var request = reader.Read();

        // Assert
        Assert.Equal(new[] { "pedidos", "facturas" }, request.Queues);
    }

    // Cuando la entrada termina antes de completar los datos, entonces se lanza EndOfStreamException.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10)]
    public void When_input_ends_early_should_throw_end_of_stream(int answeredLines)
    {
        // Arrange
        string[] answers =
        [
            "origen.local", "5672", "usuario1", "clave1", "/",
        "destino.local", "5673", "usuario2", "clave2", "vhost2"
        ];
        var input = new StringReader(string.Concat(answers.Take(answeredLines).Select(answer => answer + Environment.NewLine)));
        var reader = new ConsoleMoveRequestReader(input, new StringWriter());

        // Act & Assert
        Assert.Throws<EndOfStreamException>(() => reader.Read());
    }

    // Cuando el puerto no es válido, entonces se avisa y se vuelve a preguntar.
    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("65536")]
    public void When_port_is_invalid_should_warn_and_ask_again(string invalidPort)
    {
        // Arrange
        var input = new StringReader(string.Join(Environment.NewLine,
            "origen.local", invalidPort, "5672", "usuario1", "clave1", "/",
            "destino.local", "5673", "usuario2", "clave2", "vhost2",
            "pedidos"));
        var output = new StringWriter();
        var reader = new ConsoleMoveRequestReader(input, output);

        // Act
        var request = reader.Read();

        // Assert
        Assert.Equal(5672, request.Source.Port);
        var text = output.ToString();
        Assert.Equal(2, Regex.Count(text, "Origen - Puerto"));
        Assert.Contains("El puerto debe ser un número", text);
    }

    // Cuando la entrada termina mientras se repite la pregunta del puerto, entonces no se queda en un bucle.
    [Fact]
    public void When_input_ends_while_asking_the_port_again_should_throw_end_of_stream()
    {
        // Arrange
        var input = new StringReader(string.Join(Environment.NewLine, "origen.local", "abc"));
        var reader = new ConsoleMoveRequestReader(input, new StringWriter());

        // Act & Assert
        Assert.Throws<EndOfStreamException>(() => reader.Read());
    }

    // Cuando el vhost se deja vacío, entonces se usa el vhost por defecto sin volver a preguntar.
    [Fact]
    public void When_vhost_is_empty_should_use_the_default_vhost()
    {
        // Arrange
        var input = new StringReader(string.Join(Environment.NewLine,
            "origen.local", "5672", "usuario1", "clave1", "",
            "destino.local", "5673", "usuario2", "clave2", "",
            "pedidos"));
        var reader = new ConsoleMoveRequestReader(input, new StringWriter());

        // Act
        var request = reader.Read();

        // Assert
        Assert.Equal("/", request.Source.Vhost);
        Assert.Equal("/", request.Destination.Vhost);
    }

    // Cuando un dato no es válido, entonces se avisa y se vuelve a preguntar solo ese dato.
    [Theory]
    [InlineData(0, "", "Origen - Host", "El host es obligatorio.")]
    [InlineData(0, "   ", "Origen - Host", "El host es obligatorio.")]
    [InlineData(2, "", "Origen - Usuario", "El usuario es obligatorio.")]
    [InlineData(3, "", "Origen - Contraseña", "La contraseña es obligatoria.")]
    [InlineData(4, "   ", "Origen - Vhost", "El vhost no puede ser solo espacios")]
    public void When_an_answer_is_invalid_should_warn_and_ask_only_that_one_again(
        int position, string invalidAnswer, string prompt, string warning)
    {
        // Arrange
        List<string> answers =
        [
            "origen.local", "5672", "usuario1", "clave1", "/",
        "destino.local", "5673", "usuario2", "clave2", "vhost2",
        "pedidos"
        ];
        answers.Insert(position, invalidAnswer);
        var output = new StringWriter();
        var reader = new ConsoleMoveRequestReader(new StringReader(string.Join(Environment.NewLine, answers)), output);

        // Act
        var request = reader.Read();

        // Assert
        Assert.Equal("origen.local", request.Source.Host);
        Assert.Equal("usuario1", request.Source.Username);
        Assert.Equal("clave1", request.Source.Password);
        Assert.Equal("/", request.Source.Vhost);
        var text = output.ToString();
        Assert.Equal(2, Regex.Count(text, prompt));
        Assert.Contains(warning, text);
    }

    // Cuando la lista de colas no es válida, entonces se avisa y se vuelven a preguntar solo las colas.
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("pedidos,")]
    [InlineData("pedidos,pedidos")]
    public void When_queues_are_invalid_should_warn_and_ask_only_them_again(string invalidQueues)
    {
        // Arrange
        var input = new StringReader(string.Join(Environment.NewLine,
            "origen.local", "5672", "usuario1", "clave1", "/",
            "destino.local", "5673", "usuario2", "clave2", "vhost2",
            invalidQueues, "pedidos,facturas"));
        var output = new StringWriter();
        var reader = new ConsoleMoveRequestReader(input, output);

        // Act
        var request = reader.Read();

        // Assert
        Assert.Equal(new[] { "pedidos", "facturas" }, request.Queues);
        var text = output.ToString();
        Assert.Equal(2, Regex.Count(text, "Colas"));
        Assert.Equal(1, Regex.Count(text, "Origen - Host"));
        Assert.Contains("Escribe al menos una cola", text);
    }

    // Cuando la entrada termina mientras se repite la pregunta de las colas, entonces no se queda en un bucle.
    [Fact]
    public void When_input_ends_while_asking_the_queues_again_should_throw_end_of_stream()
    {
        // Arrange
        var reader = new ConsoleMoveRequestReader(ValidInput("pedidos,"), new StringWriter());

        // Act & Assert
        Assert.Throws<EndOfStreamException>(() => reader.Read());
    }
}