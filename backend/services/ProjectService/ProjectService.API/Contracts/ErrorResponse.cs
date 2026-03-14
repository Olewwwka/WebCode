namespace ProjectService.API.Contracts;

public class ErrorResponse
{
    public required string Error { get; init; }
    public string? Code { get; init; }
    public required string Message { get; init; }
    public object? Details { get; init; }
}


