using IdentityService.Core.Abstractions.Services;
using IdentityService.Core.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace IdentityService.Application.Services
{
    public class AccessTokenService : IAccessTokenService
    {
        private readonly JwtOptions _jwtOptions;

        public AccessTokenService(IOptions<JwtOptions> options)
        {
            _jwtOptions = options.Value;
        }

        public string GenerateAccessToken(Guid userId, string name, string email, string role)
        {
            var userClaims = new List<Claim>()
            {
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Name, name),
                new(ClaimTypes.Email, email),
                new(ClaimTypes.Role, role)
            };

            var secretKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));

            var credentials = new SigningCredentials(secretKey, SecurityAlgorithms.HmacSha256);

            var accessToken = new JwtSecurityToken(
                issuer: _jwtOptions.Issuer,
                audience: _jwtOptions.Audience,
                claims: userClaims,
                expires: DateTime.UtcNow.AddHours(_jwtOptions.ExpiryHours),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(accessToken);
        }

        public ClaimsPrincipal ValidateAccessToken(string accessToken)
        {
            var accessTokenHandler = new JwtSecurityTokenHandler();

            var accesTokenValidationParametrs = new TokenValidationParameters()
            {
                ValidateIssuer = true,
                ValidIssuer = _jwtOptions.Issuer,

                ValidateAudience = true,
                ValidAudience = _jwtOptions.Audience,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SecretKey)),

                ClockSkew = TimeSpan.Zero,
                ValidateLifetime = true,
            };
            var claims = accessTokenHandler.ValidateToken(accessToken, accesTokenValidationParametrs, out SecurityToken validatedToken);

            return claims;
        }
    }
}
