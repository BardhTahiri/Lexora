namespace Lexora.Domain.ApiResponse;

public class ErrorResponse : ApiResponse
{
    public string Message { get; }

    public ErrorResponse(string message, int statusCode = 400)
    {
        if (statusCode < 400 || statusCode > 599)
            throw new ArgumentOutOfRangeException(nameof(statusCode));
        Message = message;
        StatusCode = statusCode;
    }
}
