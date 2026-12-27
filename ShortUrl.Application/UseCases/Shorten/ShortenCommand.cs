using MediatR;

namespace ShortUrl.Application.UseCases.Shorten
{
    public record ShortenCommand(string Id, string LongUrl) : IRequest<string>;
}
