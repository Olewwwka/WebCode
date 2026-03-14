namespace FileService.Core.Exceptions;

public class FileUploadFailedException : Exception
{
    public FileUploadFailedException(string message) : base(message)
    {
    }

    public FileUploadFailedException(string message, Exception innerException) : base(message, innerException)
    {
    }
}


