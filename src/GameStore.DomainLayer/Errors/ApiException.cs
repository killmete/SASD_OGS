// Domain Layer (errors): exception a service throws when a request must fail with a given HTTP status (400/404/409/422).
namespace GameStore.DomainLayer.Errors;

/// <summary>
/// Thrown by services to stop a use case with a clear message. ApiExceptionHandler turns it into ProblemDetails.
/// Why an exception: services stay plain C# methods that return DTOs, and every error goes through one place.
/// </summary>
public class ApiException : Exception
{
    /// <summary>HTTP status code to return, e.g. 404 or 422.</summary>
    public int StatusCode { get; }

    /// <summary>Creates an error with a status code and a message that becomes ProblemDetails.detail.</summary>
    public ApiException(int statusCode, string detail) : base(detail)
    {
        StatusCode = statusCode;
    }

    /// <summary>400: the request data is invalid (empty, duplicate, negative, unknown genre id).</summary>
    public static ApiException BadRequest(string detail) => new(StatusCodes.Status400BadRequest, detail);

    /// <summary>404: customer, seller, game or account not found.</summary>
    public static ApiException NotFound(string detail) => new(StatusCodes.Status404NotFound, detail);

    /// <summary>409: conflict, e.g. the game is already in the Game List.</summary>
    public static ApiException Conflict(string detail) => new(StatusCodes.Status409Conflict, detail);

    /// <summary>422: a business rule failed (insufficient funds, frozen account, refund not allowed, wrong game status).</summary>
    public static ApiException BusinessRule(string detail) => new(StatusCodes.Status422UnprocessableEntity, detail);
}
