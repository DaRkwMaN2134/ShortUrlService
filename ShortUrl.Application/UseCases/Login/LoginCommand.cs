using MediatR;

namespace ShortUrl.Application.UseCases.Login
{
    public record class LoginCommand(string UserId, string Password) : IRequest<string?>;
}
