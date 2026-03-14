namespace IdentityService.Core.Exceptions
{
    public class RequestAlreadyExistsException : Exception
    {
        public RequestAlreadyExistsException(string message) : base(message)
        {
            
        }
    }
}
