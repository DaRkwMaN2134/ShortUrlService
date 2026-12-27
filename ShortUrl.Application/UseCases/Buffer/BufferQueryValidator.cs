using FluentValidation;

namespace ShortUrl.Application.UseCases.Buffer
{
    public class BufferQueryValidator : AbstractValidator<BufferQuery>
    {
        public BufferQueryValidator()
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage("Id не может быть пустым");
        }
    }
}
