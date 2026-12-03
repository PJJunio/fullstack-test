namespace backend_fullstacktest.Contracts;

/// <summary>
/// Dados para criar um investimento.
/// </summary>
/// <param name="Owner">Nome do dono do investimento.</param>
/// <param name="CreationDate">Data de criação (hoje ou no passado), no formato yyyy-MM-dd.</param>
/// <param name="Amount">Valor investido, maior que zero.</param>
public record CreateInvestmentRequest(string Owner, DateOnly CreationDate, decimal Amount);

/// <summary>
/// Dados para sacar um investimento.
/// </summary>
/// <param name="WithdrawalDate">Data do saque (entre a criação e hoje), no formato yyyy-MM-dd.</param>
public record WithdrawInvestmentRequest(DateOnly WithdrawalDate);

/// <summary>
/// Situação do investimento.
/// </summary>
public enum InvestmentStatus
{
    Active,
    Withdrawn,
}

/// <summary>
/// Investimento com valores calculados. Gains e ExpectedBalance consideram os meses completos
/// até hoje ou, se já sacado, até a data do saque.
/// </summary>
/// <param name="Id">Identificador do investimento.</param>
/// <param name="Owner">Nome do dono.</param>
/// <param name="CreationDate">Data de criação.</param>
/// <param name="InitialAmount">Valor investido.</param>
/// <param name="Gains">Ganhos acumulados (0,52% ao mês, composto).</param>
/// <param name="ExpectedBalance">Saldo esperado: valor investido + ganhos.</param>
/// <param name="Status">active ou withdrawn.</param>
/// <param name="Withdrawal">Detalhes do saque; nulo enquanto o investimento estiver ativo.</param>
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
/// <param name="WithdrawalDate">Data do saque.</param>
/// <param name="GrossAmount">Valor bruto: valor investido + ganhos até a data do saque.</param>
/// <param name="TaxRate">Alíquota aplicada sobre o ganho (0.225, 0.185 ou 0.15).</param>
/// <param name="Tax">Imposto cobrado.</param>
/// <param name="NetAmount">Valor líquido recebido: bruto - imposto.</param>
public record WithdrawalResponse(
    DateOnly WithdrawalDate,
    decimal GrossAmount,
    decimal TaxRate,
    decimal Tax,
    decimal NetAmount);

/// <summary>
/// Página de investimentos.
/// </summary>
/// <param name="Items">Investimentos da página.</param>
/// <param name="Page">Número da página (começa em 1).</param>
/// <param name="PageSize">Quantidade máxima de itens por página.</param>
/// <param name="TotalCount">Total de investimentos que atendem aos filtros.</param>
/// <param name="TotalPages">Total de páginas.</param>
/// <param name="TotalBalance">
/// Soma do saldo esperado dos investimentos ativos que atendem aos filtros, considerando todas as páginas.
/// </param>
public record InvestmentListResponse(
    IReadOnlyList<InvestmentResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    decimal TotalBalance);
