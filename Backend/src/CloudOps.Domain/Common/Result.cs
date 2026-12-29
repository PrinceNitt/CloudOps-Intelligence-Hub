namespace CloudOps.Domain.Common;

/// <summary>
/// Represents the outcome of an operation: success or failure with an associated error.
/// </summary>
public class Result
{
    protected internal Result(bool isSuccess, Error error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    public static Result Success() => new(true, Error.None);
    public static Result Failure(Error error) => new(false, error);
}

/// <summary>
/// Typed result carrying a value on success.
/// </summary>
/// <typeparam name="T">The type of the success value.</typeparam>
public class Result<T> : Result
{
    protected internal Result(bool isSuccess, Error error, T value)
        : base(isSuccess, error)
    {
        Value = value;
    }

    public T Value { get; }

    public static Result<T> Success(T value) => new(true, Error.None, value);
    public static new Result<T> Failure(Error error) => new(false, error, default!);
}

/// <summary>
/// Represents an error with a code and a message.
/// </summary>
public sealed class Error
{
    public static readonly Error None = new(string.Empty, string.Empty);

    private Error(string code, string message)
    {
        Code = code;
        Message = message;
    }

    public string Code { get; }
    public string Message { get; }

    public static Error Failure(string code, string message) => new(code, message);
}
