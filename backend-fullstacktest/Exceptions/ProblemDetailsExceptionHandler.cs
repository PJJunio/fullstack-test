using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace backend_fullstacktest.Exceptions;

/// <summary>
/// Converte as exceções conhecidas em respostas ProblemDetails (RFC 9457):
/// 404 não encontrado, 409 já sacado, 400 regra de negócio violada ou requisição malformada.
/// Demais exceções seguem para o tratamento padrão (500).
/// </summary>
public class ProblemDetailsExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            InvestmentNotFoundException => (StatusCodes.Status404NotFound, "Investimento não encontrado", exception.Message),
            InvestmentAlreadyWithdrawnException => (StatusCodes.Status409Conflict, "Investimento já sacado", exception.Message),
            DomainException => (StatusCodes.Status400BadRequest, "Dados inválidos", exception.Message),
            BadHttpRequestException => (StatusCodes.Status400BadRequest, "Requisição inválida",
                "O corpo ou os parâmetros da requisição estão ausentes ou em formato inválido."),
            _ => (0, string.Empty, string.Empty),
        };

        if (status == 0)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail },
        });
    }
}
