using AutoOrganize.Library.Services.PathNameGenerators.Contexts;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal sealed class LiteralToken<TContext> : IFileNameToken<TContext>
    where TContext : struct, IFileNameGenerationContext
{
    private readonly string _text;

    public LiteralToken(ReadOnlySpan<char> text)
    {
        _text = text.ToString();
    }

    public bool Append(ref FileNameBuilder builder, in TContext context)
    {
        builder.Append(_text);
        return _text.Length > 0;
    }
}
