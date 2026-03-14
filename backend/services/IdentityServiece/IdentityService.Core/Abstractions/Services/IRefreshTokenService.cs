using IdentityService.Core.Entities;

namespace IdentityService.Core.Abstractions.Services
{
    public interface IRefreshTokenService
    {
        RefreshToken GenerateRefreshToken(Guid id);
        Task SaveRefreshTokenAsync(RefreshToken refreshToken);
        Task<RefreshToken?> GetRefreshTokenAsync(string token);
        Task DeleteRefreshTokenAsync(string token);
    }
}
