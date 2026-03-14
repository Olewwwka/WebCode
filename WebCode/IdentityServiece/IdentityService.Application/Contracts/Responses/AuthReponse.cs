using IdentityService.Core.Entities;

namespace IdentityService.Application.Contracts.Responses
{
    public record AuthReponse(string AccessToken, RefreshToken RefreshToken)
    {
    }
}
