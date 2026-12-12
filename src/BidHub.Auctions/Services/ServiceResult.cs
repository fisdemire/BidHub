namespace BidHub.Auctions.Services;

public enum ServiceError
{
    NotFound,
    Conflict,
    Validation
}

public class ServiceResult<T>
{
    public T? Value { get; private init; }
    public ServiceError? Error { get; private init; }
    public string? Message { get; private init; }
    public Dictionary<string, string[]>? Errors { get; private init; }

    public bool IsSuccess => Error is null;

    public static ServiceResult<T> Ok(T value) => new() { Value = value };
    public static ServiceResult<T> NotFound() => new() { Error = ServiceError.NotFound };
    public static ServiceResult<T> Conflict(string message) =>
        new() { Error = ServiceError.Conflict, Message = message };
    public static ServiceResult<T> Invalid(Dictionary<string, string[]> errors) =>
        new() { Error = ServiceError.Validation, Errors = errors };
}