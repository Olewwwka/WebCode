namespace FileService.Core.Exceptions;

public class FileAccessDeniedException : Exception
{
    public FileAccessDeniedException(string message) : base(message)
    {
    }

    public FileAccessDeniedException(string message, Exception innerException) : base(message, innerException)
    {
    }
}


