namespace backend_fullstacktest.Services;

/// <summary>
/// Ganho do investimento: 0,52% pago todo mês no dia da criação, de forma composta.
/// Quando o dia da criação não existe no mês (ex.: dia 31), o pagamento ocorre no último dia do mês.
/// </summary>
public class GainCalculator
{
    public const decimal MonthlyRate = 0.0052m;

    public int CompletedMonths(DateOnly creationDate, DateOnly referenceDate)
    {
        if (referenceDate < creationDate)
        {
            throw new ArgumentOutOfRangeException(
                nameof(referenceDate), "A data de referência não pode ser anterior à data de criação.");
        }

        var months = (referenceDate.Year - creationDate.Year) * 12 + referenceDate.Month - creationDate.Month;

        // DateOnly.AddMonths ajusta para o último dia do mês, o que atende à regra de pagamento.
        return creationDate.AddMonths(months) > referenceDate ? months - 1 : months;
    }

    public decimal ExpectedBalance(decimal amount, DateOnly creationDate, DateOnly referenceDate)
    {
        var months = CompletedMonths(creationDate, referenceDate);

        var balance = amount;
        for (var i = 0; i < months; i++)
        {
            balance *= 1 + MonthlyRate;
        }

        return Math.Round(balance, 2, MidpointRounding.AwayFromZero);
    }

    public decimal Gain(decimal amount, DateOnly creationDate, DateOnly referenceDate) =>
        ExpectedBalance(amount, creationDate, referenceDate) - amount;
}
