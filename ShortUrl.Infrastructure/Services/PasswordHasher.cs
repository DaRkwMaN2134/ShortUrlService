using Microsoft.AspNetCore.Identity;
using ShortUrl.Application.Interfaces;
using ShortUrl.Domain.Models;
using static StackExchange.Redis.Role;

namespace ShortUrl.Infrastructure.Services
{
    public class PasswordHasher : IPasswordHasher
    {
        private readonly PasswordHasher<object> _hasher = new();

        public async Task<string> HashPasswordAsync(string password) => _hasher.HashPassword(null!, password);

        public async Task<bool> VerifyPasswordAsync(string password, string passwordHash)
        {
            var result = _hasher.VerifyHashedPassword(null, passwordHash, password);
            if (result == PasswordVerificationResult.Success)
            {
                return true;
            }
            else if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
