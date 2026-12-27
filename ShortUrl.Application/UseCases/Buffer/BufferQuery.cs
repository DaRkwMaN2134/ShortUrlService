using MediatR;
using ShortUrl.Application.DTO;

namespace ShortUrl.Application.UseCases.Buffer
{
    public record BufferQuery(string Id) : IRequest<List<BufferDTO>>;
}
