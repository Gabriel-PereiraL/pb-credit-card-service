using Microsoft.EntityFrameworkCore;

namespace CreditCardService;

public sealed class CardDb(DbContextOptions<CardDb> options) : DbContext(options)
{
    public DbSet<CreditCard> Cards => Set<CreditCard>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.Entity<CreditCard>().HasIndex(card => new { card.PropostaId, card.Posicao }).IsUnique();
}
