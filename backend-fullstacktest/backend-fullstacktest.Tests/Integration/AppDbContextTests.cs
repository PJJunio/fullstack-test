using backend_fullstacktest.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend_fullstacktest.Tests.Integration;

/// <summary>
/// Testa o mapeamento do Investment contra um SQLite real em memória.
/// Cada leitura usa um DbContext novo para garantir que os dados vieram do banco, e não do cache do EF.
/// </summary>
public sealed class AppDbContextTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    private readonly SqliteTestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Persists_and_reads_back_an_investment()
    {
        var investment = Investment.Create("Ana", new DateOnly(2026, 1, 10), 1234.56m, Today);
        await SaveAsync(investment);

        await using var context = _database.CreateContext();
        var stored = await context.Investments.FindAsync(investment.Id);

        Assert.NotNull(stored);
        Assert.Equal("Ana", stored.Owner);
        Assert.Equal(new DateOnly(2026, 1, 10), stored.CreationDate);
        Assert.Equal(1234.56m, stored.Amount);
        Assert.Null(stored.WithdrawalDate);
        Assert.False(stored.IsWithdrawn);
    }

    [Fact]
    public async Task Persists_the_withdrawal_date()
    {
        var investment = Investment.Create("Ana", new DateOnly(2026, 1, 10), 1000m, Today);
        await SaveAsync(investment);

        await using (var context = _database.CreateContext())
        {
            var stored = await context.Investments.FindAsync(investment.Id);
            stored!.Withdraw(new DateOnly(2026, 3, 1), Today);
            await context.SaveChangesAsync();
        }

        await using var readContext = _database.CreateContext();
        var withdrawn = await readContext.Investments.FindAsync(investment.Id);

        Assert.Equal(new DateOnly(2026, 3, 1), withdrawn!.WithdrawalDate);
        Assert.True(withdrawn.IsWithdrawn);
    }

    [Fact]
    public async Task Owner_comparison_ignores_case()
    {
        await SaveAsync(
            Investment.Create("Ana Souza", new DateOnly(2026, 1, 1), 1000m, Today),
            Investment.Create("Bruno", new DateOnly(2026, 2, 1), 1000m, Today),
            Investment.Create("ana souza", new DateOnly(2026, 3, 1), 1000m, Today));

        await using var context = _database.CreateContext();
        var count = await context.Investments.CountAsync(i => i.Owner == "ANA SOUZA");

        Assert.Equal(2, count);
    }

    [Fact]
    public async Task Creation_date_can_be_used_for_ordering()
    {
        await SaveAsync(
            Investment.Create("Ana", new DateOnly(2025, 12, 31), 1000m, Today),
            Investment.Create("Ana", new DateOnly(2026, 2, 1), 1000m, Today),
            Investment.Create("Ana", new DateOnly(2026, 1, 15), 1000m, Today));

        await using var context = _database.CreateContext();
        var dates = await context.Investments
            .OrderByDescending(i => i.CreationDate)
            .Select(i => i.CreationDate)
            .ToListAsync();

        Assert.Equal([new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 15), new DateOnly(2025, 12, 31)], dates);
    }

    private async Task SaveAsync(params Investment[] investments)
    {
        await using var context = _database.CreateContext();
        context.Investments.AddRange(investments);
        await context.SaveChangesAsync();
    }
}
