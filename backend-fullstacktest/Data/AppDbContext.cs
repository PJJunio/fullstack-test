using backend_fullstacktest.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend_fullstacktest.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Investment> Investments => Set<Investment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Investment>(entity =>
        {
            entity.ToTable("Investments");
            entity.HasKey(i => i.Id);

            // NOCASE: o filtro por dono ignora maiúsculas/minúsculas (no SQLite, apenas para letras ASCII).
            entity.Property(i => i.Owner).IsRequired().HasMaxLength(200).UseCollation("NOCASE");
            entity.HasIndex(i => i.Owner);

            // O SQLite não tem tipo decimal: o EF grava como TEXT, sem perder precisão.
            entity.Property(i => i.Amount).HasPrecision(18, 2);

            entity.Property(i => i.CreationDate).IsRequired();
            entity.Property(i => i.WithdrawalDate);

            entity.Ignore(i => i.IsWithdrawn);
        });
    }
}
