using backend_fullstacktest.Contracts;
using backend_fullstacktest.Exceptions;
using backend_fullstacktest.Services;

namespace backend_fullstacktest.Tests.Integration;

public sealed class InvestmentServiceTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    private readonly SqliteTestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private InvestmentService CreateService() =>
        new(_database.CreateContext(), new GainCalculator(), new TaxCalculator(), new FixedTimeProvider(Today));

    private Task<InvestmentResponse> CreateAsync(string owner, string creationDate, decimal amount = 1000m) =>
        CreateService().CreateAsync(new CreateInvestmentRequest(owner, DateOnly.Parse(creationDate), amount));

    [Fact]
    public async Task CreateAsync_persists_and_returns_the_investment()
    {
        var created = await CreateAsync("Ana", "2026-06-15", 1000m);

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Ana", created.Owner);
        Assert.Equal(new DateOnly(2026, 6, 15), created.CreationDate);
        Assert.Equal(1000m, created.InitialAmount);
        Assert.Equal(0m, created.Gains);
        Assert.Equal(1000m, created.ExpectedBalance);
        Assert.Equal(InvestmentStatus.Active, created.Status);
        Assert.Null(created.Withdrawal);

        var stored = await _database.CreateContext().Investments.FindAsync(created.Id);
        Assert.NotNull(stored);
    }

    [Fact]
    public async Task CreateAsync_rejects_creation_date_in_the_future()
    {
        await Assert.ThrowsAsync<DomainException>(() => CreateAsync("Ana", "2026-06-16"));
    }

    [Fact]
    public async Task GetByIdAsync_returns_gains_and_expected_balance_until_today()
    {
        var created = await CreateAsync("Ana", "2025-06-15", 1000m); // 12 meses completos

        var investment = await CreateService().GetByIdAsync(created.Id);

        Assert.Equal(1000m, investment.InitialAmount);
        Assert.Equal(64.22m, investment.Gains);
        Assert.Equal(1064.22m, investment.ExpectedBalance);
        Assert.Equal(InvestmentStatus.Active, investment.Status);
    }

    [Fact]
    public async Task GetByIdAsync_throws_when_not_found()
    {
        await Assert.ThrowsAsync<InvestmentNotFoundException>(() => CreateService().GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task WithdrawAsync_returns_the_taxed_amount()
    {
        var created = await CreateAsync("Ana", "2025-06-15", 1000m);

        // 2026-06-14: 11 meses completos, menos de 1 ano -> 22,5%
        var withdrawn = await CreateService().WithdrawAsync(created.Id, new WithdrawInvestmentRequest(new DateOnly(2026, 6, 14)));

        // 1000 * 1,0052^11 = 1058,71 -> ganho 58,71 -> imposto 13,21 -> líquido 1045,50
        Assert.Equal(InvestmentStatus.Withdrawn, withdrawn.Status);
        Assert.Equal(58.71m, withdrawn.Gains);
        Assert.Equal(1058.71m, withdrawn.ExpectedBalance);
        Assert.NotNull(withdrawn.Withdrawal);
        Assert.Equal(new DateOnly(2026, 6, 14), withdrawn.Withdrawal.WithdrawalDate);
        Assert.Equal(1058.71m, withdrawn.Withdrawal.GrossAmount);
        Assert.Equal(0.225m, withdrawn.Withdrawal.TaxRate);
        Assert.Equal(13.21m, withdrawn.Withdrawal.Tax);
        Assert.Equal(1045.50m, withdrawn.Withdrawal.NetAmount);
    }

    [Fact]
    public async Task GetByIdAsync_freezes_the_balance_at_the_withdrawal_date()
    {
        var created = await CreateAsync("Ana", "2025-06-15", 1000m);
        await CreateService().WithdrawAsync(created.Id, new WithdrawInvestmentRequest(new DateOnly(2025, 8, 15)));

        var investment = await CreateService().GetByIdAsync(created.Id);

        // 2 meses até o saque, mesmo que hoje já tenham se passado 12
        Assert.Equal(10.43m, investment.Gains);
        Assert.Equal(1010.43m, investment.ExpectedBalance);
        Assert.Equal(InvestmentStatus.Withdrawn, investment.Status);
        Assert.Equal(1010.43m - 2.35m, investment.Withdrawal!.NetAmount); // 10,43 * 22,5% = 2,35
    }

    [Fact]
    public async Task WithdrawAsync_rejects_a_second_withdrawal()
    {
        var created = await CreateAsync("Ana", "2025-06-15");
        await CreateService().WithdrawAsync(created.Id, new WithdrawInvestmentRequest(new DateOnly(2026, 1, 1)));

        await Assert.ThrowsAsync<InvestmentAlreadyWithdrawnException>(() =>
            CreateService().WithdrawAsync(created.Id, new WithdrawInvestmentRequest(new DateOnly(2026, 2, 1))));
    }

    [Fact]
    public async Task WithdrawAsync_rejects_date_in_the_future()
    {
        var created = await CreateAsync("Ana", "2025-06-15");

        await Assert.ThrowsAsync<DomainException>(() =>
            CreateService().WithdrawAsync(created.Id, new WithdrawInvestmentRequest(Today.AddDays(1))));
    }

    [Fact]
    public async Task WithdrawAsync_throws_when_not_found()
    {
        await Assert.ThrowsAsync<InvestmentNotFoundException>(() =>
            CreateService().WithdrawAsync(Guid.NewGuid(), new WithdrawInvestmentRequest(Today)));
    }

    [Fact]
    public async Task ListAsync_paginates_newest_first()
    {
        foreach (var date in new[] { "2026-01-01", "2026-02-01", "2026-03-01", "2026-04-01", "2026-05-01" })
        {
            await CreateAsync("Ana", date);
        }

        var page = await CreateService().ListAsync(owner: null, page: 2, pageSize: 2);

        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
        Assert.Equal([new DateOnly(2026, 3, 1), new DateOnly(2026, 2, 1)], page.Items.Select(i => i.CreationDate));
    }

    [Fact]
    public async Task ListAsync_filters_by_owner()
    {
        await CreateAsync("Ana Souza", "2026-01-01");
        await CreateAsync("Bruno", "2026-02-01");
        await CreateAsync("ana souza", "2026-03-01");

        var page = await CreateService().ListAsync(owner: " Ana Souza ", page: 1, pageSize: 10);

        Assert.Equal(2, page.TotalCount);
        Assert.All(page.Items, i => Assert.Equal("ana souza", i.Owner, ignoreCase: true));
    }

    [Fact]
    public async Task ListAsync_items_include_balance_and_status()
    {
        var created = await CreateAsync("Ana", "2025-06-15", 1000m);
        await CreateService().WithdrawAsync(created.Id, new WithdrawInvestmentRequest(new DateOnly(2025, 8, 15)));
        await CreateAsync("Ana", "2026-05-15", 500m);

        var page = await CreateService().ListAsync(owner: "Ana", page: 1, pageSize: 10);

        Assert.Collection(page.Items,
            active =>
            {
                Assert.Equal(InvestmentStatus.Active, active.Status);
                Assert.Equal(502.60m, active.ExpectedBalance); // 1 mês: 500 * 1,0052
            },
            withdrawn =>
            {
                Assert.Equal(InvestmentStatus.Withdrawn, withdrawn.Status);
                Assert.Equal(1010.43m, withdrawn.ExpectedBalance);
            });
    }

    [Fact]
    public async Task ListAsync_returns_empty_page_beyond_the_last_one()
    {
        await CreateAsync("Ana", "2026-01-01");

        var page = await CreateService().ListAsync(owner: null, page: 3, pageSize: 10);

        Assert.Equal(1, page.TotalCount);
        Assert.Empty(page.Items);
    }

    [Theory]
    [InlineData("2026-02-01", "2026-04-01", new[] { "2026-04-01", "2026-03-01", "2026-02-01" })] // limites inclusos
    [InlineData("2026-03-01", null, new[] { "2026-05-01", "2026-04-01", "2026-03-01" })]
    [InlineData(null, "2026-02-01", new[] { "2026-02-01", "2026-01-01" })]
    [InlineData("2026-03-15", "2026-03-20", new string[0])]
    public async Task ListAsync_filters_by_creation_date_range(string? from, string? to, string[] expectedDates)
    {
        foreach (var date in new[] { "2026-01-01", "2026-02-01", "2026-03-01", "2026-04-01", "2026-05-01" })
        {
            await CreateAsync("Ana", date);
        }

        var page = await CreateService().ListAsync(
            owner: null, page: 1, pageSize: 10, from: ParseDate(from), to: ParseDate(to));

        Assert.Equal(expectedDates.Length, page.TotalCount);
        Assert.Equal(expectedDates.Select(DateOnly.Parse), page.Items.Select(i => i.CreationDate));
    }

    [Fact]
    public async Task ListAsync_combines_owner_and_date_filters()
    {
        await CreateAsync("Ana", "2026-01-01");
        await CreateAsync("Bruno", "2026-02-01");
        await CreateAsync("Ana", "2026-03-01");

        var page = await CreateService().ListAsync(
            owner: "Ana", page: 1, pageSize: 10, from: new DateOnly(2026, 2, 1), to: null);

        var item = Assert.Single(page.Items);
        Assert.Equal(new DateOnly(2026, 3, 1), item.CreationDate);
    }

    [Fact]
    public async Task ListAsync_rejects_from_after_to()
    {
        await Assert.ThrowsAsync<DomainException>(() => CreateService().ListAsync(
            owner: null, page: 1, pageSize: 10, from: new DateOnly(2026, 3, 1), to: new DateOnly(2026, 2, 1)));
    }

    private static DateOnly? ParseDate(string? value) => value is null ? null : DateOnly.Parse(value);

    [Fact]
    public async Task ListAsync_total_balance_sums_active_investments_of_all_pages()
    {
        await CreateAsync("Ana", "2025-06-15", 1000m); // 12 meses: 1064,22
        await CreateAsync("Ana", "2026-05-15", 500m);  // 1 mês: 502,60
        await CreateAsync("Ana", "2026-06-15", 200m);  // hoje: 200,00
        var withdrawn = await CreateAsync("Ana", "2026-01-15", 3000m);
        await CreateService().WithdrawAsync(withdrawn.Id, new WithdrawInvestmentRequest(Today)); // sacado: fora do total

        var page = await CreateService().ListAsync(owner: null, page: 1, pageSize: 1);

        Assert.Single(page.Items);
        Assert.Equal(1766.82m, page.TotalBalance);
    }

    [Fact]
    public async Task ListAsync_total_balance_respects_the_filters()
    {
        await CreateAsync("Ana", "2025-06-15", 1000m);
        await CreateAsync("Bruno", "2026-05-15", 500m);
        await CreateAsync("Ana", "2026-06-15", 200m);

        var byOwner = await CreateService().ListAsync(owner: "Ana", page: 1, pageSize: 10);
        var byDate = await CreateService().ListAsync(
            owner: null, page: 1, pageSize: 10, from: new DateOnly(2026, 5, 1), to: null);

        Assert.Equal(1264.22m, byOwner.TotalBalance);
        Assert.Equal(702.60m, byDate.TotalBalance);
    }

    [Fact]
    public async Task ListAsync_total_balance_is_zero_without_active_investments()
    {
        var page = await CreateService().ListAsync(owner: null, page: 1, pageSize: 10);

        Assert.Equal(0m, page.TotalBalance);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task ListAsync_rejects_invalid_pagination(int page, int pageSize)
    {
        await Assert.ThrowsAsync<DomainException>(() => CreateService().ListAsync(owner: null, page, pageSize));
    }
}
