using IdentityService.Core.Entities;

namespace IdentityService.Core.Abstractions.Repositories
{
    public interface IRefreshTokenRepository
    {
        Task SetTokenAsync(string key, string value, TimeSpan expiry);
        Task DeleteTokenAsync(string refreshToken);
        Task<RefreshToken?> GetTokenAsync(string refreshToken);
    }
}
