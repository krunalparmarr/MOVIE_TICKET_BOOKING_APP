namespace BookingService.Exceptions;

public class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public AppException(int statusCode, string code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public static AppException Validation(string message) => new(400, "ValidationFailed", message);
    public static AppException Forbidden(string message) => new(403, "Forbidden", message);
    public static AppException NotFound(string message) => new(404, "NotFound", message);
    public static AppException Conflict(string code, string message) => new(409, code, message);
    public static AppException DependencyUnavailable(string message) => new(503, "ShowServiceUnavailable", message);
}
