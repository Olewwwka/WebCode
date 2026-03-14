using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Abstractions.Services;
using IdentityService.Core.Entities;
using System.Text.Json;

namespace IdentityService.Application.Services
{
    public class RefreshTokenService : IRefreshTokenService
    {
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        public RefreshTokenService(IRefreshTokenRepository refreshTokenRepository)
        {
            _refreshTokenRepository = refreshTokenRepository;
        }
        public async Task DeleteRefreshTokenAsync(string token)
        {
            await _refreshTokenRepository.DeleteTokenAsync(token);
        }
        public RefreshToken GenerateRefreshToken(Guid id)
        {
            var now = DateTime.UtcNow;
            return new RefreshToken
            {
                Token = Guid.NewGuid().ToString(),
                UserId = id,
                CreatedAt = now,
                ExpiresAt = now.AddHours(10)
            };
        }
        public async Task<RefreshToken?> GetRefreshTokenAsync(string token)
        {
            return await _refreshTokenRepository.GetTokenAsync(token);
        }
        public async Task SaveRefreshTokenAsync(RefreshToken refreshToken)
        {
            var token = JsonSerializer.Serialize(refreshToken);

            var expiry = refreshToken.ExpiresAt - refreshToken.CreatedAt;

            await _refreshTokenRepository.SetTokenAsync(refreshToken.Token, token, expiry);
        }
    }
}
