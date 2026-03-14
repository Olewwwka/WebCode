namespace FileService.Core.Exceptions;

public class InvalidFileOperationException : Exception
{
    public InvalidFileOperationException(string message) : base(message)
    {
    }

    public InvalidFileOperationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}


