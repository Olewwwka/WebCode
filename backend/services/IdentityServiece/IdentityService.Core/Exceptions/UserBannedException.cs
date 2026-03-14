namespace IdentityService.Core.Exceptions
{
    public class UserBannedException : Exception
    {
        public UserBannedException(string message) : base(message)
        {
        }
    }
}
