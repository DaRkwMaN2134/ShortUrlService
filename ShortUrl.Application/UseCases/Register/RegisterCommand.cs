using MediatR;

namespace ShortUrl.Application.UseCases.Register
{
    public record RegisterCommand(string DeviceId, string Username, string UserId, string Password) : IRequest<string?>;
}
