using backend_fullstacktest.Services;

namespace backend_fullstacktest.Tests.Unit;

public class TaxCalculatorTests
{
    private readonly TaxCalculator _calculator = new();

    [Theory]
    [InlineData("2025-03-10", "2025-03-10", "0.225")]
    [InlineData("2025-03-10", "2026-03-09", "0.225")] // um dia antes de completar 1 ano
    [InlineData("2025-03-10", "2026-03-10", "0.185")] // exatamente 1 ano
    [InlineData("2025-03-10", "2027-03-10", "0.185")] // exatamente 2 anos
    [InlineData("2025-03-10", "2027-03-11", "0.15")]  // um dia depois de completar 2 anos
    [InlineData("2020-03-10", "2026-03-10", "0.15")]
    public void Rate_depends_on_the_investment_age_at_withdrawal(
        string creation, string withdrawal, string expected)
    {
        var rate = _calculator.Rate(DateOnly.Parse(creation), DateOnly.Parse(withdrawal));

        Assert.Equal(ParseDecimal(expected), rate);
    }

    [Fact]
    public void Rate_rejects_withdrawal_before_creation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _calculator.Rate(new DateOnly(2026, 3, 10), new DateOnly(2026, 3, 9)));
    }

    // Exemplo do README: investido 1000,00, saldo 1200,00, imposto apenas sobre os 200,00 de ganho.
    [Theory]
    [InlineData("2025-03-10", "2025-09-10", "45.00")]
    [InlineData("2025-03-10", "2026-09-10", "37.00")]
    [InlineData("2025-03-10", "2028-03-10", "30.00")]
    public void Tax_applies_the_rate_only_to_the_gain(string creation, string withdrawal, string expected)
    {
        var tax = _calculator.Tax(200m, DateOnly.Parse(creation), DateOnly.Parse(withdrawal));

        Assert.Equal(ParseDecimal(expected), tax);
    }

    [Fact]
    public void Tax_is_rounded_to_cents()
    {
        // 64,22 * 22,5% = 14,4495 -> 14,45
        var tax = _calculator.Tax(64.22m, new DateOnly(2025, 3, 10), new DateOnly(2025, 9, 10));

        Assert.Equal(14.45m, tax);
    }

    [Fact]
    public void Tax_is_zero_when_there_is_no_gain()
    {
        var tax = _calculator.Tax(0m, new DateOnly(2026, 3, 10), new DateOnly(2026, 3, 20));

        Assert.Equal(0m, tax);
    }

    private static decimal ParseDecimal(string value) =>
        decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
