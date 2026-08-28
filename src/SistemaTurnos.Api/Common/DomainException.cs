namespace SistemaTurnos.Api.Common;

public enum DomainErrorKind
{
    Validation,
    NotFound,
    Conflict,
    Forbidden
}

/// <summary>
/// Excepción de negocio. El <see cref="DomainExceptionHandler"/> la traduce a un
/// <c>ProblemDetails</c> con el código HTTP adecuado.
/// </summary>
public class DomainException : Exception
{
    public DomainErrorKind Kind { get; }

    public DomainException(DomainErrorKind kind, string message) : base(message) => Kind = kind;

    public static DomainException NotFound(string message) => new(DomainErrorKind.NotFound, message);
    public static DomainException Conflict(string message) => new(DomainErrorKind.Conflict, message);
    public static DomainException Validation(string message) => new(DomainErrorKind.Validation, message);
    public static DomainException Forbidden(string message) => new(DomainErrorKind.Forbidden, message);
}
