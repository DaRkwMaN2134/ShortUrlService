using FluentValidation;
using ShortUrl.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace ShortUrl.Application.UseCases.Login
{
    public class LoginValidator : AbstractValidator<LoginCommand>
    {
        private readonly IUserRepository _userRepository;
        public LoginValidator(IUserRepository userRepository)
        {
            _userRepository = userRepository;

            RuleFor(p => p.Password).NotEmpty().MinimumLength(8).MaximumLength(20);
            RuleFor(u => u.UserId).NotEmpty();
        }
    }
}
