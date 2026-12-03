using System.Globalization;
using backend_fullstacktest.Contracts;
using backend_fullstacktest.Exceptions;
using backend_fullstacktest.Services;

namespace backend_fullstacktest.Endpoints;

/// <summary>
/// Rotas de investimentos. Cumprem o papel dos controllers: recebem a requisição,
/// delegam ao InvestmentService e devolvem a resposta HTTP. Erros viram ProblemDetails no ExceptionHandler.
/// </summary>
public static class InvestmentEndpoints
{
    public const int DefaultPageSize = 10;

    public static IEndpointRouteBuilder MapInvestmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/investments").WithTags("Investments");

        group.MapPost("", async (CreateInvestmentRequest request, InvestmentService service, CancellationToken ct) =>
            {
                var investment = await service.CreateAsync(request, ct);
                return TypedResults.Created($"/investments/{investment.Id}", investment);
            })
            .WithName("CreateInvestment")
            .WithSummary("Cria um investimento")
            .WithDescription("A data de criação pode ser hoje ou no passado. O valor deve ser maior que zero.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapGet("{id:guid}", async (Guid id, InvestmentService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetByIdAsync(id, ct)))
            .WithName("GetInvestment")
            .WithSummary("Consulta um investimento")
            .WithDescription(
                "Retorna o valor inicial, os ganhos e o saldo esperado (0,52% ao mês, composto). " +
                "Se o investimento já foi sacado, os valores vão até a data do saque e incluem o imposto.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("{id:guid}/withdrawal",
                async (Guid id, WithdrawInvestmentRequest request, InvestmentService service, CancellationToken ct) =>
                    TypedResults.Ok(await service.WithdrawAsync(id, request, ct)))
            .WithName("WithdrawInvestment")
            .WithSummary("Saca um investimento")
            .WithDescription(
                "Saca o valor total (inicial + ganhos); saque parcial não é suportado. " +
                "A data deve estar entre a criação e hoje. O imposto incide só sobre o ganho: " +
                "22,5% (menos de 1 ano), 18,5% (de 1 a 2 anos) ou 15% (mais de 2 anos).")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("", async (
                InvestmentService service,
                CancellationToken ct,
                string? owner,
                string? from,
                string? to,
                int page = 1,
                int pageSize = DefaultPageSize) =>
                TypedResults.Ok(await service.ListAsync(
                    owner, page, pageSize, ParseIsoDate(from, nameof(from)), ParseIsoDate(to, nameof(to)), ct)))
            .WithName("ListInvestments")
            .WithSummary("Lista investimentos (paginado)")
            .WithDescription(
                "Ordenado do mais recente para o mais antigo. Filtros opcionais: dono (ignora maiúsculas/minúsculas) " +
                "e intervalo da data de criação com from e to (yyyy-MM-dd, inclusos). " +
                $"page começa em 1; pageSize entre 1 e {InvestmentService.MaxPageSize} (padrão {DefaultPageSize}).")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }

    /// <summary>
    /// Datas na query só no formato yyyy-MM-dd. O binding padrão do DateOnly usa a cultura invariante
    /// e aceitaria "01/03/2026" como 3 de janeiro, enquanto no Brasil isso significa 1º de março.
    /// </summary>
    private static DateOnly? ParseIsoDate(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new DomainException($"O parâmetro '{parameterName}' deve estar no formato yyyy-MM-dd.");
    }
}
