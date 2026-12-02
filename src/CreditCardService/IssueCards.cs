using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CreditCardService;

public sealed class IssueCards(CardDb db, ILogger<IssueCards> logger)
{
    public async Task HandleAsync(PropostaGerada message, CancellationToken cancellationToken)
    {
        if (message.Version != 1 || message.EventId == Guid.Empty || message.PropostaId == Guid.Empty || message.ClienteId == Guid.Empty)
            throw new InvalidDataException("Contrato PropostaGerada inválido ou incompatível.");
        var (quantity, limit) = CardPolicy.For(message.Score, message.Status);
        if (quantity == 0) return;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existing = await db.Cards.Where(x => x.PropostaId == message.PropostaId).ToListAsync(cancellationToken);
        if (existing.Count > 0)
        {
            if (existing.Count != quantity || existing.Any(x => x.ClienteId != message.ClienteId || x.Limite != limit))
                throw new InvalidDataException("Evento incompatível com emissão existente.");
            return;
        }
        for (var position = 1; position <= quantity; position++)
            db.Cards.Add(new CreditCard { PropostaId = message.PropostaId, ClienteId = message.ClienteId, Posicao = position, Limite = limit });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            var saved = await db.Cards.AsNoTracking().Where(x => x.PropostaId == message.PropostaId).ToListAsync(cancellationToken);
            if (saved.Count != quantity || saved.Any(x => x.ClienteId != message.ClienteId || x.Limite != limit)) throw;
        }
        logger.LogInformation("Emissão da proposta {PropostaId} do cliente {ClienteId}: {Quantity} cartão(ões)",
            message.PropostaId, message.ClienteId, quantity);
    }
}
