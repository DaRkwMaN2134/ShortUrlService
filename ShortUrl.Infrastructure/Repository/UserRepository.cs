using DeviceDetectorNET.Parser.Device;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShortUrl.Domain.Interfaces;
using ShortUrl.Domain.Models;

namespace ShortUrl.Infrastructure.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _dbContext;
        private readonly ILogger<UserRepository> _logger;
        public UserRepository(AppDbContext dbContext, ILogger<UserRepository> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task UpdateOrCreateUserAsync(string deviceId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(deviceId)) return;

            var time = DateTime.UtcNow;

            await _dbContext.Database.ExecuteSqlInterpolatedAsync($@"
                    INSERT INTO ""users"" (""DeviceId"", ""LastSeenAt"", ""UserId"", ""IpAddress"", ""Device"", ""OS"", ""Resolution"", ""CreatedAt"", ""IsRegistered"")
                    VALUES ({deviceId}, {time}, {null}, {null}, {null}, {null}, {null}, {time}, {false})
                    ON CONFLICT (""DeviceId"") DO UPDATE
                    SET ""LastSeenAt"" = EXCLUDED.""LastSeenAt""", cancellationToken);
        }

        /* public async Task CreateRegisteredUserAsync(string deviceid, string userid)  добавим реализацию когда нужно будет добавить JWT для юзера
        {
        } */




        public async Task<User?> GetByIdAsync(string id, CancellationToken cancellationToken)
        {
            if(string.IsNullOrEmpty(id)) return null;

            if (long.TryParse(id, out var userId))
            {
                var user = await _dbContext.users.FirstOrDefaultAsync(d => d.Id == userId, cancellationToken);
                if (user == null)
                {
                    _logger.LogInformation("[Юзер по ID {Id} не найден]", userId);
                    return null;
                }
                else
                {
                    return user;
                }
            }

            if (Guid.TryParse(id, out _))
            {
                var user = await _dbContext.users.FirstOrDefaultAsync(d => d.DeviceId == id, cancellationToken);
                if (user == null)
                {
                    _logger.LogInformation("[Юзер по ID {Id} не найден]", id);
                    return null;
                }
                else
                {
                    return user;
                }
            }

            return null;   
        }

        public async Task<bool> IsUserIdFreeAsync(string userId, CancellationToken cancellationToken)
        {
            var user = await _dbContext.users.FirstOrDefaultAsync(d => d.UserId == userId, cancellationToken);
            if (user == null)
            {
                _logger.LogInformation("[Юзер по USER ID {UserId} не найден]", userId);
                return true;
            }
            else
            {
                return false;
            }
        }


        public async Task<bool> IsRegisteredByDeviceIdAsync(string deviceId, CancellationToken cancellationToken)
        {
            bool isRegistered = await _dbContext.users.AnyAsync(d => d.DeviceId == deviceId && d.IsRegistered);
            
            if (isRegistered) return false;
            
            return true;
        }


        public async Task UpdateUserAsync(User currentUser, CancellationToken cancellationToken)
        {
            if (currentUser == null) return;

            _dbContext.users.Update(currentUser);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<long> UpdateToRegisteredUserAsync(string deviceId, string userId, string username, string passwordHash, CancellationToken cancellationToken)
        {
            var id = await _dbContext.users.Where(u => u.DeviceId == deviceId).Select(u => u.Id).FirstOrDefaultAsync(cancellationToken);
            await _dbContext.users
                   .Where(u => u.DeviceId == deviceId)
                   .ExecuteUpdateAsync(setters => setters
                       .SetProperty(u => u.UserId, userId)
                       .SetProperty(u => u.Username, username)
                       .SetProperty(u => u.IsRegistered, true)
                       .SetProperty(u => u.Password, passwordHash),
                       cancellationToken);

                return id;
        }

        public async Task<(long Id, string? passwordHash)> GetPasswordHashByUserIdAsync(string userId, CancellationToken cancellationToken)
        {
            return await _dbContext.users
                .AsNoTracking()
                .Where(u => u.UserId == userId && u.IsRegistered)
                .Select(u => new ValueTuple<long, string>(u.Id, u.Password))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task CleanupAnonymousUsersAsync(CancellationToken cancellationToken)
        {
            await _dbContext.users.Where(r => r.IsRegistered == false && r.LastSeenAt < DateTime.UtcNow.AddDays(-30)).ExecuteDeleteAsync(cancellationToken);
        }
    }
}
