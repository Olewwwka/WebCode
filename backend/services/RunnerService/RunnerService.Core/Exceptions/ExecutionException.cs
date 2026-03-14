namespace RunnerService.Core.Exceptions;

public class ExecutionException : Exception
{
    public ExecutionException(string message) : base(message) { }
    public ExecutionException(string message, Exception innerException) : base(message, innerException) { }
}

public class JobNotFoundException : ExecutionException
{
    public JobNotFoundException(Guid jobId) : base($"Job with ID {jobId} not found") { }
}

public class JobTimeoutException : ExecutionException
{
    public JobTimeoutException(int timeoutSeconds) : base($"Job execution timeout after {timeoutSeconds} seconds") { }
}

public class ResourceLimitExceededException : ExecutionException
{
    public ResourceLimitExceededException(string resource) : base($"Resource limit exceeded: {resource}") { }
}

public class UnsupportedLanguageException : ExecutionException
{
    public UnsupportedLanguageException(string language) : base($"Unsupported language: {language}") { }
}

