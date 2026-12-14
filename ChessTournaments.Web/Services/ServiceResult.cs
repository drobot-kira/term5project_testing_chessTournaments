namespace ChessTournaments.Web.Services;

public class ServiceResult
{
    public bool IsSuccess { get; protected set; }
    public string? ErrorMessage { get; protected set; }

    public static ServiceResult Ok() => new() { IsSuccess = true };

    public static ServiceResult Fail(string errorMessage) => new()
    {
        IsSuccess = false,
        ErrorMessage = errorMessage
    };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private set; }

    public static ServiceResult<T> Ok(T data) => new()
    {
        IsSuccess = true,
        Data = data
    };

    public new static ServiceResult<T> Fail(string errorMessage) => new()
    {
        IsSuccess = false,
        ErrorMessage = errorMessage
    };
}