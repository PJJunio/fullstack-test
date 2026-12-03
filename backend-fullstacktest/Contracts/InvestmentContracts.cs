namespace backend_fullstacktest.Contracts;

public record CreateInvestmentRequest(string Owner, DateOnly CreationDate, decimal Amount);

public record WithdrawInvestmentRequest(DateOnly WithdrawalDate);

public enum InvestmentStatus
{
    Active,
    Withdrawn,
}

/// <summary>
/// Investimento com valores calculados. Gains e ExpectedBalance consideram os meses completos
/// até hoje ou, se já sacado, até a data do saque.
/// </summary>
public record InvestmentResponse(
    Guid Id,
    string Owner,
    DateOnly CreationDate,
    decimal InitialAmount,
    decimal Gains,
    decimal ExpectedBalance,
    InvestmentStatus Status,
    WithdrawalResponse? Withdrawal);

/// <summary>
/// Detalhes do saque: valor bruto (inicial + ganhos), imposto sobre o ganho e valor líquido.
/// </summary>
public record WithdrawalResponse(
    DateOnly WithdrawalDate,
    decimal GrossAmount,
    decimal TaxRate,
    decimal Tax,
    decimal NetAmount);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);
