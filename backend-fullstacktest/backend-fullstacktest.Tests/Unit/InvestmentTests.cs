using backend_fullstacktest.Entities;
using backend_fullstacktest.Exceptions;

namespace backend_fullstacktest.Tests.Unit;

public class InvestmentTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    [Fact]
    public void Create_sets_owner_creation_date_and_amount()
    {
        var investment = Investment.Create("  Ana Souza  ", new DateOnly(2026, 1, 10), 1000m, Today);

        Assert.NotEqual(Guid.Empty, investment.Id);
        Assert.Equal("Ana Souza", investment.Owner);
        Assert.Equal(new DateOnly(2026, 1, 10), investment.CreationDate);
        Assert.Equal(1000m, investment.Amount);
        Assert.Null(investment.WithdrawalDate);
        Assert.False(investment.IsWithdrawn);
    }

    [Fact]
    public void Create_accepts_today_as_creation_date()
    {
        var investment = Investment.Create("Ana", Today, 1000m, Today);

        Assert.Equal(Today, investment.CreationDate);
    }

    [Fact]
    public void Create_rejects_creation_date_in_the_future()
    {
        Assert.Throws<DomainException>(() => Investment.Create("Ana", Today.AddDays(1), 1000m, Today));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("-1000")]
    public void Create_rejects_amount_that_is_not_positive(string amount)
    {
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<DomainException>(() => Investment.Create("Ana", Today, value, Today));
    }

    [Theory]
    [InlineData("100.999")]
    [InlineData("0.001")]
    [InlineData("1000.0001")]
    public void Create_rejects_amount_with_more_than_two_decimal_places(string amount)
    {
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<DomainException>(() => Investment.Create("Ana", Today, value, Today));
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("100.5")]
    [InlineData("100.50")]
    [InlineData("100.500")]
    public void Create_accepts_amount_with_up_to_two_decimal_places(string amount)
    {
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        var investment = Investment.Create("Ana", Today, value, Today);

        Assert.Equal(value, investment.Amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_rejects_empty_owner(string? owner)
    {
        Assert.Throws<DomainException>(() => Investment.Create(owner!, Today, 1000m, Today));
    }

    [Fact]
    public void Withdraw_records_the_withdrawal_date()
    {
        var investment = Investment.Create("Ana", new DateOnly(2026, 1, 10), 1000m, Today);

        investment.Withdraw(new DateOnly(2026, 3, 1), Today);

        Assert.True(investment.IsWithdrawn);
        Assert.Equal(new DateOnly(2026, 3, 1), investment.WithdrawalDate);
    }

    [Fact]
    public void Withdraw_accepts_the_creation_date_and_today()
    {
        var sameDay = Investment.Create("Ana", new DateOnly(2026, 1, 10), 1000m, Today);
        var untilToday = Investment.Create("Ana", new DateOnly(2026, 1, 10), 1000m, Today);

        sameDay.Withdraw(new DateOnly(2026, 1, 10), Today);
        untilToday.Withdraw(Today, Today);

        Assert.Equal(new DateOnly(2026, 1, 10), sameDay.WithdrawalDate);
        Assert.Equal(Today, untilToday.WithdrawalDate);
    }

    [Fact]
    public void Withdraw_rejects_date_before_creation()
    {
        var investment = Investment.Create("Ana", new DateOnly(2026, 1, 10), 1000m, Today);

        Assert.Throws<DomainException>(() => investment.Withdraw(new DateOnly(2026, 1, 9), Today));
        Assert.False(investment.IsWithdrawn);
    }

    [Fact]
    public void Withdraw_rejects_date_in_the_future()
    {
        var investment = Investment.Create("Ana", new DateOnly(2026, 1, 10), 1000m, Today);

        Assert.Throws<DomainException>(() => investment.Withdraw(Today.AddDays(1), Today));
        Assert.False(investment.IsWithdrawn);
    }

    [Fact]
    public void Withdraw_happens_only_once()
    {
        var investment = Investment.Create("Ana", new DateOnly(2026, 1, 10), 1000m, Today);
        investment.Withdraw(new DateOnly(2026, 3, 1), Today);

        Assert.Throws<InvestmentAlreadyWithdrawnException>(() =>
            investment.Withdraw(new DateOnly(2026, 4, 1), Today));
        Assert.Equal(new DateOnly(2026, 3, 1), investment.WithdrawalDate);
    }
}
