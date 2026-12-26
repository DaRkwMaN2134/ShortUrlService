using FluentValidation;
using ShortUrl.Domain.Interfaces;

namespace ShortUrl.Application.UseCases.Register
{
    public class RegisterValidator : AbstractValidator<RegisterCommand>
    {
        private readonly IUserRepository _userRepository;
        public RegisterValidator(IUserRepository userRepository)
        {
            _userRepository = userRepository;

            RuleFor(p => p.Password).NotEmpty().MinimumLength(8).WithMessage("Пароль слишком маленький").MaximumLength(20).WithMessage("Пароль слишком большой");
            RuleFor(u => u.Username).NotEmpty().MaximumLength(20).WithMessage("Слишкой длинный Username");
            RuleFor(u => u.UserId).NotEmpty().MaximumLength(40).WithMessage("Слишком длинный UserId").MustAsync(BeUniqueUserId).WithMessage("Такой UserId занят");
            RuleFor(d => d.DeviceId).NotEmpty().MustAsync(AlreadyRegisteredByDeviceId).WithMessage("Уже зарегистрирован");

        }

        private async Task<bool> BeUniqueUserId(string userId, CancellationToken cancellationToken)
        {
            return await _userRepository.IsUserIdFreeAsync(userId, cancellationToken);
        }

        private async Task<bool> AlreadyRegisteredByDeviceId(string deviceId, CancellationToken cancellationToken)
        {
            return await _userRepository.IsRegisteredByDeviceIdAsync(deviceId, cancellationToken);
        }

    }
}
