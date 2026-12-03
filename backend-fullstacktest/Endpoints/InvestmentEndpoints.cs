using backend_fullstacktest.Contracts;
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
        });

        group.MapGet("{id:guid}", async (Guid id, InvestmentService service, CancellationToken ct) =>
            TypedResults.Ok(await service.GetByIdAsync(id, ct)));

        group.MapPost("{id:guid}/withdrawal",
            async (Guid id, WithdrawInvestmentRequest request, InvestmentService service, CancellationToken ct) =>
                TypedResults.Ok(await service.WithdrawAsync(id, request, ct)));

        group.MapGet("", async (
            InvestmentService service,
            CancellationToken ct,
            string? owner,
            int page = 1,
            int pageSize = DefaultPageSize) =>
            TypedResults.Ok(await service.ListAsync(owner, page, pageSize, ct)));

        return app;
    }
}
