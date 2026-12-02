using CreditCardService;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CreditCardService.Tests;

public sealed class IssueCardsTests
{
    [Fact]
    public async Task Reentrega_nao_duplica_cartoes()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new CardDb(new DbContextOptionsBuilder<CardDb>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var handler = new IssueCards(db, NullLogger<IssueCards>.Instance);
        var message = new PropostaGerada(Guid.NewGuid(), 1, Guid.NewGuid(), Guid.NewGuid(), 501, "Aprovado", DateTimeOffset.UtcNow);

        await handler.HandleAsync(message, CancellationToken.None);
        await handler.HandleAsync(message with { EventId = Guid.NewGuid() }, CancellationToken.None);

        var cards = await db.Cards.AsNoTracking().ToListAsync();
        Assert.Equal(2, cards.Count);
        Assert.All(cards, card => Assert.Equal(5000m, card.Limite));
        Assert.Equal(new[] { 1, 2 }, cards.Select(card => card.Posicao).Order().ToArray());
    }

    [Fact]
    public async Task Negativa_nao_persiste_cartao()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new CardDb(new DbContextOptionsBuilder<CardDb>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var handler = new IssueCards(db, NullLogger<IssueCards>.Instance);

        await handler.HandleAsync(new PropostaGerada(Guid.NewGuid(), 1, Guid.NewGuid(), Guid.NewGuid(), 100, "Negado", DateTimeOffset.UtcNow), CancellationToken.None);

        Assert.Empty(await db.Cards.ToListAsync());
    }

    [Fact]
    public async Task Evento_alterado_nao_muda_emissao_existente()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new CardDb(new DbContextOptionsBuilder<CardDb>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var handler = new IssueCards(db, NullLogger<IssueCards>.Instance);
        var message = new PropostaGerada(Guid.NewGuid(), 1, Guid.NewGuid(), Guid.NewGuid(), 101, "Aprovado", DateTimeOffset.UtcNow);
        await handler.HandleAsync(message, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidDataException>(() => handler.HandleAsync(message with { Score = 501 }, CancellationToken.None));
        Assert.Single(await db.Cards.ToListAsync());
    }
}
