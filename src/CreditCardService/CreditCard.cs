namespace CreditCardService;

public sealed class CreditCard
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PropostaId { get; set; }
    public Guid ClienteId { get; set; }
    public int Posicao { get; set; }
    public decimal Limite { get; set; }
    public DateTimeOffset CriadoEm { get; set; } = DateTimeOffset.UtcNow;
}
public sealed record PropostaGerada(Guid EventId, int Version, Guid PropostaId, Guid ClienteId,
    int Score, string Status, DateTimeOffset OccurredAt);
