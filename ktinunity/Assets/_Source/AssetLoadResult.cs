using System;

public readonly struct AssetLoadResult<T>
{
    public bool Success { get; }
    public T Value { get; }
    public AssetLoadError Error { get; }
    public string Message { get; }
    public Exception Exception { get; }

    private AssetLoadResult(bool success, T value, AssetLoadError error, string message, Exception exception)
    {
        Success = success;
        Value = value;
        Error = error;
        Message = message;
        Exception = exception;
    }

    public static AssetLoadResult<T> Ok(T value)
    {
        return new AssetLoadResult<T>(true, value, AssetLoadError.None, string.Empty, null);
    }

    public static AssetLoadResult<T> Fail(AssetLoadError error, string message, Exception exception = null)
    {
        return new AssetLoadResult<T>(false, default, error, message, exception);
    }
}