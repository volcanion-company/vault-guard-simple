namespace VaultGuard.Services.Results;

/// <summary>
/// Generic result wrapper for service operations.
/// </summary>
/// <typeparam name="T">The type of data returned on success.</typeparam>
public class ServiceResult<T>
{
    public bool IsSuccess { get; private init; }
    public T? Data { get; private init; }
    public string? ErrorCode { get; private init; }
    public string? ErrorMessage { get; private init; }
    public IDictionary<string, string[]>? ValidationErrors { get; private init; }

    private ServiceResult() { }

    public static ServiceResult<T> Success(T data)
    {
        return new ServiceResult<T>
        {
            IsSuccess = true,
            Data = data
        };
    }

    public static ServiceResult<T> Failure(string errorCode, string errorMessage)
    {
        return new ServiceResult<T>
        {
            IsSuccess = false,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage
        };
    }

    public static ServiceResult<T> ValidationFailure(IDictionary<string, string[]> errors)
    {
        return new ServiceResult<T>
        {
            IsSuccess = false,
            ErrorCode = "VALIDATION_ERROR",
            ErrorMessage = "One or more validation errors occurred.",
            ValidationErrors = errors
        };
    }

    public static ServiceResult<T> NotFound(string message = "Resource not found.")
    {
        return new ServiceResult<T>
        {
            IsSuccess = false,
            ErrorCode = "NOT_FOUND",
            ErrorMessage = message
        };
    }

    public static ServiceResult<T> Unauthorized(string message = "Unauthorized access.")
    {
        return new ServiceResult<T>
        {
            IsSuccess = false,
            ErrorCode = "UNAUTHORIZED",
            ErrorMessage = message
        };
    }

    public static ServiceResult<T> Forbidden(string message = "Access forbidden.")
    {
        return new ServiceResult<T>
        {
            IsSuccess = false,
            ErrorCode = "FORBIDDEN",
            ErrorMessage = message
        };
    }

    public static ServiceResult<T> Conflict(string message)
    {
        return new ServiceResult<T>
        {
            IsSuccess = false,
            ErrorCode = "CONFLICT",
            ErrorMessage = message
        };
    }

    public static ServiceResult<T> TooManyRequests(string message = "Too many requests. Please try again later.")
    {
        return new ServiceResult<T>
        {
            IsSuccess = false,
            ErrorCode = "TOO_MANY_REQUESTS",
            ErrorMessage = message
        };
    }

    public static ServiceResult<T> BadRequest(string message)
    {
        return new ServiceResult<T>
        {
            IsSuccess = false,
            ErrorCode = "BAD_REQUEST",
            ErrorMessage = message
        };
    }
}

/// <summary>
/// Non-generic result for operations that don't return data.
/// </summary>
public class ServiceResult
{
    public bool IsSuccess { get; private init; }
    public string? ErrorCode { get; private init; }
    public string? ErrorMessage { get; private init; }
    public IDictionary<string, string[]>? ValidationErrors { get; private init; }

    private ServiceResult() { }

    public static ServiceResult Success()
    {
        return new ServiceResult { IsSuccess = true };
    }

    public static ServiceResult Failure(string errorCode, string errorMessage)
    {
        return new ServiceResult
        {
            IsSuccess = false,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage
        };
    }

    public static ServiceResult ValidationFailure(IDictionary<string, string[]> errors)
    {
        return new ServiceResult
        {
            IsSuccess = false,
            ErrorCode = "VALIDATION_ERROR",
            ErrorMessage = "One or more validation errors occurred.",
            ValidationErrors = errors
        };
    }

    public static ServiceResult NotFound(string message = "Resource not found.")
    {
        return new ServiceResult
        {
            IsSuccess = false,
            ErrorCode = "NOT_FOUND",
            ErrorMessage = message
        };
    }

    public static ServiceResult Unauthorized(string message = "Unauthorized access.")
    {
        return new ServiceResult
        {
            IsSuccess = false,
            ErrorCode = "UNAUTHORIZED",
            ErrorMessage = message
        };
    }

    public static ServiceResult Conflict(string message)
    {
        return new ServiceResult
        {
            IsSuccess = false,
            ErrorCode = "CONFLICT",
            ErrorMessage = message
        };
    }

    public static ServiceResult BadRequest(string message)
    {
        return new ServiceResult
        {
            IsSuccess = false,
            ErrorCode = "BAD_REQUEST",
            ErrorMessage = message
        };
    }
}
