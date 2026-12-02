using System.Text.Json;
using CreditCardService;

namespace CreditCardService.Tests;

[Trait("Category", "Unit")]
public sealed class EventContractTests
{
    [Theory]
    [InlineData("eventId")]
    [InlineData("version")]
    [InlineData("propostaId")]
    [InlineData("clienteId")]
    [InlineData("score")]
    [InlineData("status")]
    [InlineData("occurredAt")]
    public void Campo_obrigatorio_ausente_e_rejeitado(string field)
    {
        var message = new PropostaGerada(Guid.NewGuid(), 1, Guid.NewGuid(), Guid.NewGuid(), 0, "Negado", DateTimeOffset.UtcNow);
        var json = JsonSerializer.SerializeToNode(message, RabbitMq.Json)!.AsObject();
        Assert.True(json.Remove(field));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<PropostaGerada>(json.ToJsonString(), RabbitMq.Json));
    }

    [Fact]
    public void Score_zero_explicito_continua_valido()
    {
        var expected = new PropostaGerada(Guid.NewGuid(), 1, Guid.NewGuid(), Guid.NewGuid(), 0, "Negado", DateTimeOffset.UtcNow);
        var message = JsonSerializer.Deserialize<PropostaGerada>(JsonSerializer.Serialize(expected, RabbitMq.Json), RabbitMq.Json)!;
        Assert.Equal(expected, message);
        Assert.Equal((0, 0m), CardPolicy.For(message.Score, message.Status));
    }
}
