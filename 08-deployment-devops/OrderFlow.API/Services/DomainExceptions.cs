namespace OrderFlow.API.Services;

public class DomainException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public sealed class DomainValidationException(string message)
    : DomainException(message, StatusCodes.Status400BadRequest);

public sealed class NotFoundException(string message)
    : DomainException(message, StatusCodes.Status404NotFound);

public sealed class ForbiddenException(string message)
    : DomainException(message, StatusCodes.Status403Forbidden);

public sealed class ConflictException(string message)
    : DomainException(message, StatusCodes.Status409Conflict);
