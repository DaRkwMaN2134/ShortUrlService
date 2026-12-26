using MediatR;
using Microsoft.Extensions.Logging;
using ShortUrl.Application.Interfaces;
using ShortUrl.Application.UseCases.Buffer;
using ShortUrl.Domain.Interfaces;
using YamlDotNet.Core.Tokens;

namespace ShortUrl.Application.UseCases.Register
{
    public class RegisterHandler : IRequestHandler<RegisterCommand, string?>
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ILogger<RegisterHandler> _logger;
        private readonly ITokenService _tokenService;
        public RegisterHandler(IUserRepository userRepository, ILogger<RegisterHandler> logger, IPasswordHasher passwordHasher, ITokenService tokenService)
        {
            _userRepository = userRepository;
            _logger = logger;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
        }

        public async Task<string> Handle(RegisterCommand request, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return string.Empty;

            var passwordHash = await _passwordHasher.HashPasswordAsync(request.Password);

             var id = await _userRepository.UpdateToRegisteredUserAsync(request.DeviceId, request.UserId, request.Username,
                 passwordHash, cancellationToken);

            var token = await _tokenService.GenerateAsync(id);

            return token;
        }
    }
}
