using ShortUrl.Domain.Models;
using System.Globalization;

namespace ShortUrl.Domain.Interfaces
{
    public interface IUserRepository
    {
        public Task UpdateOrCreateUserAsync(string deviceId, CancellationToken cancellationToken);
        public Task<User?> GetByDeviceIdAsync(string deviceId, CancellationToken cancellationToken);
        public Task<bool> IsUserIdFreeAsync(string userId, CancellationToken cancellationToken);
        public Task<bool> IsRegisteredByDeviceIdAsync(string deviceId, CancellationToken cancellationToken);
        public Task UpdateUserAsync(User user, CancellationToken cancellationToken);
        public Task<long> UpdateToRegisteredUserAsync(string deviceId, string userId, string username, string password, CancellationToken cancellationToken);
        public Task<(long Id, string? passwordHash)> GetPasswordHashByUserIdAsync(string userId, CancellationToken cancellationToken);
        public Task CleanupAnonymousUsersAsync(CancellationToken cancellationToken);
    }
}
