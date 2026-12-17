using FluentValidation;
using KnowledgeHub.Application.Abstractions;
using MediatR;

namespace KnowledgeHub.Application.Ai;

public sealed record GenerateTextCommand(string Prompt) : IRequest<GenerateTextResponse>;

public sealed record GenerateTextResponse(string Text);

public sealed class GenerateTextCommandValidator : AbstractValidator<GenerateTextCommand>
{
    public GenerateTextCommandValidator()
    {
        RuleFor(command => command.Prompt).NotEmpty().MaximumLength(8000);
    }
}

public sealed class GenerateTextCommandHandler : IRequestHandler<GenerateTextCommand, GenerateTextResponse>
{
    private readonly ILLMService _llm;

    public GenerateTextCommandHandler(ILLMService llm)
    {
        _llm = llm;
    }

    public async Task<GenerateTextResponse> Handle(GenerateTextCommand request, CancellationToken cancellationToken)
    {
        var text = await _llm.GenerateResponseAsync(request.Prompt, cancellationToken);
        return new GenerateTextResponse(text);
    }
}
