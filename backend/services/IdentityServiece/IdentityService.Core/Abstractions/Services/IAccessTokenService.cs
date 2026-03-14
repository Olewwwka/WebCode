using System.Security.Claims;

namespace IdentityService.Core.Abstractions.Services
{
    public interface IAccessTokenService
    {
        string GenerateAccessToken(Guid userId, string name, string email, string role);
        ClaimsPrincipal ValidateAccessToken(string accessToken);
    }
}
