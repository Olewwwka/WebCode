namespace ProjectService.Core.Exceptions
{
    public class InvalidProjectOperationException : Exception
    {
        public InvalidProjectOperationException(string message) : base(message) { }
    }
}
