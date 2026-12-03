namespace backend_fullstacktest.Services;

/// <summary>
/// Imposto sobre o saque, aplicado apenas à parte do ganho.
/// A alíquota depende da idade do investimento na data do saque:
/// menos de 1 ano: 22,5%; de 1 a 2 anos (inclusive): 18,5%; mais de 2 anos: 15%.
/// </summary>
public class TaxCalculator
{
    public const decimal UpToOneYearRate = 0.225m;
    public const decimal OneToTwoYearsRate = 0.185m;
    public const decimal OverTwoYearsRate = 0.15m;

    public decimal Rate(DateOnly creationDate, DateOnly withdrawalDate)
    {
        if (withdrawalDate < creationDate)
        {
            throw new ArgumentOutOfRangeException(
                nameof(withdrawalDate), "A data do saque não pode ser anterior à data de criação.");
        }

        if (withdrawalDate < creationDate.AddYears(1))
        {
            return UpToOneYearRate;
        }

        return withdrawalDate <= creationDate.AddYears(2) ? OneToTwoYearsRate : OverTwoYearsRate;
    }

    public decimal Tax(decimal gain, DateOnly creationDate, DateOnly withdrawalDate) =>
        Math.Round(gain * Rate(creationDate, withdrawalDate), 2, MidpointRounding.AwayFromZero);
}
