namespace IdentityService.Application.Contracts.Requests
{
    public record LoginUserRequest(string Email, string Password)
    {
    }
}
