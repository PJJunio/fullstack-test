using backend_fullstacktest.Contracts;
using backend_fullstacktest.Data;
using backend_fullstacktest.Entities;
using backend_fullstacktest.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace backend_fullstacktest.Services;

/// <summary>
/// Casos de uso de investimentos: criar, consultar, sacar e listar.
/// Usa o AppDbContext diretamente (o DbContext já cumpre o papel de repositório).
/// </summary>
public class InvestmentService(
    AppDbContext context,
    GainCalculator gainCalculator,
    TaxCalculator taxCalculator,
    TimeProvider timeProvider)
{
    public const int MaxPageSize = 100;

    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

    public async Task<InvestmentResponse> CreateAsync(
        CreateInvestmentRequest request, CancellationToken cancellationToken = default)
    {
        var investment = Investment.Create(request.Owner, request.CreationDate, request.Amount, Today);

        context.Investments.Add(investment);
        await context.SaveChangesAsync(cancellationToken);

        return ToResponse(investment);
    }

    public async Task<InvestmentResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var investment = await FindAsync(id, cancellationToken);

        return ToResponse(investment);
    }

    public async Task<InvestmentResponse> WithdrawAsync(
        Guid id, WithdrawInvestmentRequest request, CancellationToken cancellationToken = default)
    {
        var investment = await FindAsync(id, cancellationToken);

        investment.Withdraw(request.WithdrawalDate, Today);
        await context.SaveChangesAsync(cancellationToken);

        return ToResponse(investment);
    }

    /// <summary>
    /// Lista paginada (mais recentes primeiro). Filtros opcionais: dono e intervalo da data de criação
    /// (from e to inclusos). Inclui o saldo total dos investimentos ativos do filtro.
    /// </summary>
    public async Task<InvestmentListResponse> ListAsync(
        string? owner,
        int page,
        int pageSize,
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            throw new DomainException("A página deve ser maior ou igual a 1.");
        }

        if (pageSize is < 1 or > MaxPageSize)
        {
            throw new DomainException($"O tamanho da página deve estar entre 1 e {MaxPageSize}.");
        }

        if (from > to)
        {
            throw new DomainException("A data inicial não pode ser posterior à data final.");
        }

        var query = context.Investments.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(owner))
        {
            // A coluna Owner usa collation NOCASE: a comparação ignora maiúsculas/minúsculas.
            var normalizedOwner = owner.Trim();
            query = query.Where(i => i.Owner == normalizedOwner);
        }

        if (from is not null)
        {
            query = query.Where(i => i.CreationDate >= from);
        }

        if (to is not null)
        {
            query = query.Where(i => i.CreationDate <= to);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var investments = await query
            .OrderByDescending(i => i.CreationDate)
            .ThenBy(i => i.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        var totalBalance = await TotalActiveBalanceAsync(query, cancellationToken);

        return new InvestmentListResponse(
            investments.Select(ToResponse).ToList(), page, pageSize, totalCount, totalPages, totalBalance);
    }

    /// <summary>
    /// Soma o saldo esperado dos investimentos ativos do filtro, de todas as páginas.
    /// O ganho composto não é traduzível para SQL: busca só valor e data de criação e calcula em memória.
    /// </summary>
    private async Task<decimal> TotalActiveBalanceAsync(
        IQueryable<Investment> filtered, CancellationToken cancellationToken)
    {
        var active = await filtered
            .Where(i => i.WithdrawalDate == null)
            .Select(i => new { i.Amount, i.CreationDate })
            .ToListAsync(cancellationToken);

        var today = Today;
        return active.Sum(i => gainCalculator.ExpectedBalance(i.Amount, i.CreationDate, today));
    }

    private async Task<Investment> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await context.Investments.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
        ?? throw new InvestmentNotFoundException(id);

    private InvestmentResponse ToResponse(Investment investment)
    {
        // Depois do saque o saldo para de render: o cálculo vai só até a data do saque.
        var referenceDate = investment.WithdrawalDate ?? Today;
        var balance = gainCalculator.ExpectedBalance(investment.Amount, investment.CreationDate, referenceDate);
        var gains = balance - investment.Amount;

        WithdrawalResponse? withdrawal = null;
        if (investment.WithdrawalDate is { } withdrawalDate)
        {
            var taxRate = taxCalculator.Rate(investment.CreationDate, withdrawalDate);
            var tax = taxCalculator.Tax(gains, investment.CreationDate, withdrawalDate);
            withdrawal = new WithdrawalResponse(withdrawalDate, balance, taxRate, tax, balance - tax);
        }

        return new InvestmentResponse(
            investment.Id,
            investment.Owner,
            investment.CreationDate,
            investment.Amount,
            gains,
            balance,
            investment.IsWithdrawn ? InvestmentStatus.Withdrawn : InvestmentStatus.Active,
            withdrawal);
    }
}
