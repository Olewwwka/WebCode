namespace ProjectService.Core.Exceptions
{
    public class ProjectMemberNotFoundException : Exception
    {
        public ProjectMemberNotFoundException(string message) : base(message) { }
    }
}
