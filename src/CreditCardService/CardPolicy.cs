namespace CreditCardService;

public static class CardPolicy
{
    public static (int Quantity, decimal Limit) For(int score, string status)
    {
        if (score is < 0 or > 1000) throw new InvalidDataException("Score fora da faixa de 0 a 1000.");
        var expectedStatus = score <= 100 ? "Negado" : "Aprovado";
        if (status != expectedStatus) throw new InvalidDataException("Status incompatível com score.");
        return score switch { <= 100 => (0, 0m), <= 500 => (1, 1000m), _ => (2, 5000m) };
    }
}
