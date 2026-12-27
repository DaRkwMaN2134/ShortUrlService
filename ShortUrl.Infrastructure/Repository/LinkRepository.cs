using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShortUrl.Domain.Interfaces;
using ShortUrl.Domain.Models;

namespace ShortUrl.Infrastructure.Repository
{
    public class LinkRepository : ILinkRepository
    {
        private readonly AppDbContext _dbContext;
        private readonly ILogger<LinkRepository> _logger;
        public LinkRepository(AppDbContext dbContext, ILogger<LinkRepository> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<Link?> CreateLinkAsync(string longUrl, string shortCode, User creator, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(shortCode) || string.IsNullOrEmpty(longUrl) || creator == null) return null;

            var link = await _dbContext.links.FirstOrDefaultAsync(l => l.ShortCode == shortCode, cancellationToken);

            if(link == null)
            {
                link = new Link 
                {
                    Creator = creator,
                    LongUrl = longUrl,
                    ShortCode = shortCode,
                    CreatedAt = DateTime.UtcNow
                };
                _dbContext.links.Add(link);
                await _dbContext.SaveChangesAsync(cancellationToken);
                return link;
            }
            else
            {
                _logger.LogInformation("[LinkRepository] КОРОТКИЙ КОД {ShortCode} УЖЕ СУЩЕСТВУЕТ У ДРУГОГО ПОЛЬЗОВАТЕЛЯ", shortCode);
                return null;
            }
        }

        public async Task<string> GetLongUrlAsync(string shortCode, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(shortCode)) return string.Empty;

            var longUrl = await _dbContext.links
                .Where(s => s.ShortCode == shortCode)
                .Select(s => s.LongUrl)
                .FirstOrDefaultAsync(cancellationToken);

            if (longUrl != null) return longUrl;

            else
            {
                _logger.LogInformation("[LinkRepository] ОСНОВНАЯ ССЫЛКА ПО КОРОТКОМУ КОДУ {ShortCode} НЕ БЫЛА НАЙДЕНА", shortCode);
                return string.Empty;
            }
        }

        public async Task<string> GetShortCodeAsync(string url, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(url)) return string.Empty;

            var shortCode = await _dbContext.links
                .Where(l => l.LongUrl == url)
                .Select(l => l.ShortCode)
                .FirstOrDefaultAsync(cancellationToken);

            if (shortCode != null) return shortCode;

            else
            {
                _logger.LogInformation("[LinkRepository] КОРОТКИЙ КОД ПО ОСНОВНОЙ ССЫЛКЕ {LongUrl} НЕ БЫЛ НАЙДЕН", url);
                return string.Empty;
            }
        }

        public async Task<Link?> GetUserLinkAsync(string url, User user, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(url) || user == null) return null;

            var link = await _dbContext.links
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Creator != null && c.Creator.Id == user.Id && c.LongUrl == url, cancellationToken);

            if (link != null) return link;

            else
            {
                _logger.LogInformation("[LinkRepository] КОРОТКИЙ КОД ССЫЛКИ {LongUrl} У ПОЛЬЗОВАТЕЛЯ ПО ID {Id} НЕ БЫЛ НАЙДЕН", url, user.Id);
                return null;
            }
        }

        public async Task<List<Link>> GetUserBufferAsync(string id, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(id)) return new List<Link>();

            if(long.TryParse(id, out var userId))
            {
                var linkBuffer = await _dbContext.links
                    .AsNoTracking()
                    .Where(c => c.Creator != null && c.Creator.Id == userId).OrderByDescending(l => l.Id).Take(3).ToListAsync(cancellationToken);
                return linkBuffer;
            }

            if (Guid.TryParse(id, out _))
            {
                var linkBuffer = await _dbContext.links
                    .AsNoTracking()
                    .Where(c => c.Creator != null && c.Creator.DeviceId == id).OrderByDescending(l => l.Id).Take(3).ToListAsync(cancellationToken);
                return linkBuffer;
            }
            return new List<Link>();
        }

        public async Task<long?> GetLinkIdByShortCodeAsync(string shortCode, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(shortCode)) return null;

            var linkId = await _dbContext.links
                .Where(s => s.ShortCode == shortCode)
                .Select(s => (long?)s.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (linkId != null)
            {
                return linkId;
            }
            else
            {
                return null;
            }
        }

        public async Task<Link?> GetLinkByShortCodeAsync(string shortCode, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(shortCode)) return null;

            var link = await _dbContext.links.FirstOrDefaultAsync(s => s.ShortCode == shortCode, cancellationToken);
            if (link != null)
            {
                return link;
            }
            else
            {
                return null;
            }
        }
    }
}
