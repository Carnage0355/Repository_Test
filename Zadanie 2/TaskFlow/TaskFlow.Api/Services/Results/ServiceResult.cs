namespace TaskFlow.Api.Services.Results;

public enum ServiceErrorType
{
    NotFound,
    Validation,
    Conflict
}

public sealed record ServiceError(ServiceErrorType Type, string Message);

public sealed record ServiceResult<T>(T? Value, ServiceError? Error)
{
    public bool IsSuccess => Error is null;

    public static ServiceResult<T> Ok(T value) => new(value, null);
    public static ServiceResult<T> NotFound(string message) => new(default, new ServiceError(ServiceErrorType.NotFound, message));
    public static ServiceResult<T> Validation(string message) => new(default, new ServiceError(ServiceErrorType.Validation, message));
    public static ServiceResult<T> Conflict(string message) => new(default, new ServiceError(ServiceErrorType.Conflict, message));
}

public sealed record ServiceResult(ServiceError? Error)
{
    public bool IsSuccess => Error is null;

    public static ServiceResult Ok() => new((ServiceError?)null);
    public static ServiceResult NotFound(string message) => new(new ServiceError(ServiceErrorType.NotFound, message));
    public static ServiceResult Validation(string message) => new(new ServiceError(ServiceErrorType.Validation, message));
    public static ServiceResult Conflict(string message) => new(new ServiceError(ServiceErrorType.Conflict, message));
}