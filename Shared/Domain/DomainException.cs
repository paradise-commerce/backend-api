using Microsoft.AspNetCore.Http;

namespace Api.Shared.Domain;

/// <summary>
/// Represents a domain or business-rule error mapped to an RFC 7807 ProblemDetails response.
/// </summary>
public class DomainException(
    string message,
    int statusCode = StatusCodes.Status400BadRequest,
    string? title = null,
    string? errorCode = null) : Exception(message)
{
    public int     StatusCode { get; } = statusCode;
    public string  Title      { get; } = title ?? "Domain error";
    public string? ErrorCode  { get; } = errorCode;
}

public sealed class NotFoundException(string message, string? errorCode = "not_found")
    : DomainException(message, StatusCodes.Status404NotFound, "Resource not found", errorCode);

public sealed class ConflictException(string message, string? errorCode = "conflict")
    : DomainException(message, StatusCodes.Status409Conflict, "Conflict", errorCode);

public sealed class BusinessRuleException(string message, string? errorCode = "business_rule_violation")
    : DomainException(message, StatusCodes.Status422UnprocessableEntity, "Business rule violation", errorCode);
