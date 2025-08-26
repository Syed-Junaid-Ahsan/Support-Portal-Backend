using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TeknolojeSP.DTO.AuthDTO;
using TeknolojeSP.DTO.UserDTO;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace TeknolojeSP.Services
{
    public interface ITokenService
    {
        string GenerateToken(UserDTO user);
    }
    public class TokenService : ITokenService
    {
        private readonly JWTSettingsDTO _jwtSettings;

        public TokenService(IOptions<JWTSettingsDTO> jwtSettings)
        {
            _jwtSettings = jwtSettings.Value;
        }

        public string GenerateToken(UserDTO user)
        {
            var claims = new List<Claim>
            {
              new Claim("uid", user.Id.ToString()),
              new Claim("sid", user.SessionId.ToString()),
              new Claim("role", user.Role),
              new Claim(JwtRegisteredClaimNames.Jti, user.Jti),
            };

            claims.AddRange(user.Permissions.Select(p => new Claim("permission", p)));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
