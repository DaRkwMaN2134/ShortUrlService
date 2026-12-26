using MediatR;
using Microsoft.Extensions.Logging;
using ShortUrl.Application.Interfaces;
using ShortUrl.Application.UseCases.Register;
using ShortUrl.Domain.Interfaces;
using ShortUrl.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ShortUrl.Application.UseCases.Login
{
    public class LoginHandler : IRequestHandler<LoginCommand, string?>
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ILogger<LoginHandler> _logger;
        private readonly ITokenService _tokenService;
        public LoginHandler(IUserRepository userRepository, ILogger<LoginHandler> logger, IPasswordHasher passwordHasher, ITokenService tokenService)
        {
            _userRepository = userRepository;
            _logger = logger;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
        }

        public async Task<string?> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var userTuple = await _userRepository.GetPasswordHashByUserIdAsync(request.UserId, cancellationToken);

            if (string.IsNullOrEmpty(userTuple.passwordHash)) return string.Empty;

            var verifyPassword = await _passwordHasher.VerifyPasswordAsync(request.Password, userTuple.passwordHash);

            if (!verifyPassword) return string.Empty;

            var token = await _tokenService.GenerateAsync(userTuple.Id);

            return token;

        }
    }
}
