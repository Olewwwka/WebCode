namespace ProjectService.Core.Exceptions
{
    public class ProjectInviteExpiredException : Exception
    {
        public ProjectInviteExpiredException(string message) : base(message) { }
    }
}
