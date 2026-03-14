namespace ProjectService.Core.Exceptions
{
    public class ProjectAccessDeniedException : Exception
    {
        public ProjectAccessDeniedException(string message) : base(message) { }
    }
}
