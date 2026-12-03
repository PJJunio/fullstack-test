using backend_fullstacktest.Services;

namespace backend_fullstacktest.Tests.Unit;

public class GainCalculatorTests
{
    private readonly GainCalculator _calculator = new();

    [Theory]
    [InlineData("2026-01-15", "2026-01-15", 0)]
    [InlineData("2026-01-15", "2026-02-14", 0)]
    [InlineData("2026-01-15", "2026-02-15", 1)]
    [InlineData("2026-01-15", "2026-03-20", 2)]
    [InlineData("2025-01-15", "2026-01-15", 12)]
    [InlineData("2024-12-15", "2026-01-14", 12)]
    public void CompletedMonths_counts_only_full_months_since_creation(
        string creation, string reference, int expected)
    {
        var months = _calculator.CompletedMonths(DateOnly.Parse(creation), DateOnly.Parse(reference));

        Assert.Equal(expected, months);
    }

    [Theory]
    [InlineData("2026-01-31", "2026-02-27", 0)]
    [InlineData("2026-01-31", "2026-02-28", 1)] // não existe 31/02: paga no último dia do mês
    [InlineData("2026-01-31", "2026-03-30", 1)]
    [InlineData("2026-01-31", "2026-03-31", 2)]
    public void CompletedMonths_uses_last_day_of_month_when_creation_day_does_not_exist(
        string creation, string reference, int expected)
    {
        var months = _calculator.CompletedMonths(DateOnly.Parse(creation), DateOnly.Parse(reference));

        Assert.Equal(expected, months);
    }

    [Fact]
    public void CompletedMonths_rejects_reference_date_before_creation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _calculator.CompletedMonths(new DateOnly(2026, 1, 15), new DateOnly(2026, 1, 14)));
    }

    [Theory]
    [InlineData("2026-01-15", "2026-01-15", "1000.00")]
    [InlineData("2026-01-15", "2026-02-15", "1005.20")]
    [InlineData("2026-01-15", "2026-03-15", "1010.43")] // composto: 1000 * 1,0052^2 = 1010,427
    [InlineData("2025-01-15", "2026-01-15", "1064.22")]
    [InlineData("2024-01-15", "2026-01-15", "1132.56")]
    [InlineData("2024-01-15", "2026-02-15", "1138.44")]
    public void ExpectedBalance_applies_monthly_compound_gain_of_0_52_percent(
        string creation, string reference, string expected)
    {
        var balance = _calculator.ExpectedBalance(1000m, DateOnly.Parse(creation), DateOnly.Parse(reference));

        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), balance);
    }

    [Fact]
    public void Gain_is_the_balance_minus_the_initial_amount()
    {
        var gain = _calculator.Gain(1000m, new DateOnly(2025, 1, 15), new DateOnly(2026, 1, 15));

        Assert.Equal(64.22m, gain);
    }
}
