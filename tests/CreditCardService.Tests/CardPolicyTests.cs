using CreditCardService;

namespace CreditCardService.Tests;

public sealed class CardPolicyTests
{
    [Theory]
    [InlineData(0, "Negado", 0, 0)]
    [InlineData(100, "Negado", 0, 0)]
    [InlineData(101, "Aprovado", 1, 1000)]
    [InlineData(500, "Aprovado", 1, 1000)]
    [InlineData(501, "Aprovado", 2, 5000)]
    [InlineData(1000, "Aprovado", 2, 5000)]
    public void Emissao_respeita_faixa_e_limite_individual(int score, string status, int quantity, int limit)
        => Assert.Equal((quantity, (decimal)limit), CardPolicy.For(score, status));

    [Theory]
    [InlineData(-1, "Negado")]
    [InlineData(1001, "Aprovado")]
    [InlineData(100, "Aprovado")]
    [InlineData(101, "Negado")]
    [InlineData(501, "desconhecido")]
    public void Proposta_inconsistente_e_rejeitada(int score, string status)
        => Assert.Throws<InvalidDataException>(() => CardPolicy.For(score, status));
}
