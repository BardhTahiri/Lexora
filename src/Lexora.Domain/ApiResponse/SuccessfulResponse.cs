namespace Lexora.Domain.ApiResponse;

public class SuccessfulResponse : ApiResponse
{
    public object? Data { get; }

    public SuccessfulResponse(object? data = null, int statusCode = 200)
    {
        if (statusCode < 200 || statusCode > 299)
            throw new ArgumentOutOfRangeException(nameof(statusCode));
        if (statusCode == 204 && data is not null)
            throw new ArgumentException("A 204 response cannot contain data.", nameof(data));
        Data = data;
        StatusCode = statusCode;
    }
}
