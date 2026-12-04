namespace TaxCalculator.Core.Common;

public enum ErrorType
{
    /// <summary>Input broke a rule that needs data to check, e.g. a client that is not the user's. Maps to 400.</summary>
    Validation = 1,
    /// <summary>Maps to 404. Also used for other users' records so their existence is not revealed.</summary>
    NotFound = 2,
    /// <summary>Maps to 409.</summary>
    Conflict = 3,
    /// <summary>Maps to 401.</summary>
    Unauthorized = 4
}

public sealed record Error(ErrorType Type, string Code, string Message, string? Field = null)
{
    public static Error NotFound(string entity) => new(ErrorType.NotFound, "not_found", $"{entity} not found.");

    public static Error Invalid(string field, string message) => new(ErrorType.Validation, "invalid", message, field);

    public static Error Conflict(string field, string message) => new(ErrorType.Conflict, "conflict", message, field);

    public static Error Unauthorized(string message) => new(ErrorType.Unauthorized, "unauthorized", message);
}

public class Result
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }

    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);

    public static Result Failure(Error error) => new(error);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value) : base(null) => _value = value;

    private Result(Error error) : base(error) { }

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("A failed result has no value.");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => new(error);
}
