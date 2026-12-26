using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using ShortUrl.Application.Interfaces;
using ShortUrl.Domain.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ShortUrl.Infrastructure.Services
{
    public class TokenService : ITokenService
    {
        public async Task<string> GenerateAsync(long id)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, id.ToString()),
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("super-secret-key-at-least-32-characters-long!"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: "MyBackendApp",
                audience: "MyFrontendApp",
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
