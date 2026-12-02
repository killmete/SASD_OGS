// Domain Layer (errors): the one place that turns an ApiException into a ProblemDetails response.
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.DomainLayer.Errors;

/// <summary>
/// Exception handler registered in Program.cs. ApiException -> ProblemDetails with its status code;
/// any other exception is left to the default handler, which returns a 500 ProblemDetails.
/// </summary>
public class ApiExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    /// <summary>Writes ProblemDetails (title, status, detail) for an ApiException; returns false for other exceptions.</summary>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ApiException apiException)
        {
            return false;
        }

        httpContext.Response.StatusCode = apiException.StatusCode;
        var problem = new ProblemDetails
        {
            Status = apiException.StatusCode,
            Detail = apiException.Message,
            // Title and type are filled from the status code by the ProblemDetails service (e.g. "Not Found").
        };

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
