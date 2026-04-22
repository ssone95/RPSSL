namespace RPSSL.Core.Common;

public class Result
{
    public bool IsSuccess { get; protected set; }
    public string? ErrorMessage { get; protected set; }

    protected Result(bool isSuccess, string? errorMessage = null)
    {
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
    }

    public static Result Success()
    {
        return new Result(true);
    }

    public static Result Failure(string errorMessage)
    {
        return new Result(false, errorMessage);
    }
}


public class Result<T> : Result
{
    public T? Value { get; protected set; }

    protected Result(bool isSuccess, string? errorMessage = null) : base(isSuccess, errorMessage)
    {
    }

    public static Result<T> Success(T value)
    {
        return new Result<T>(true)
        {
            Value = value
        };
    }

    new public static Result<T> Failure(string errorMessage)
    {
        return new Result<T>(false, errorMessage);
    }
}