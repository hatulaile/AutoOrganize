using System.Diagnostics.CodeAnalysis;
using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.PathNameGenerators.Contexts;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal sealed class TagToken : IPreparableFileNameToken<FileNameGenerationContext>,
    IIndexedFileNameToken<FileNameGenerationContext>
{
    private readonly TagTokenArguments _args;

    public int PreparationPriority => _args.HasFilter ? 3 : 2;

    public string IndexChannel => TagSelectionMap.INDEX_CHANNEL;

    public int TokenIndex { get; set; }

    private TagToken(in TagTokenArguments args)
    {
        _args = args;
    }

    public static TagToken Parse(ReadOnlySpan<char> value, ParserOptions options)
    {
        var args = TagTokenArguments.Parse(value, options);
        if (args.Count.HasValue || args.RawSeparator is not null) throw new FormatException("tag 不支持 count 或 sep 参数。");
        return new TagToken(in args);
    }

    public static bool TryParse(ReadOnlySpan<char> value, ParserOptions options,
        [NotNullWhen(true)] out TagToken? token)
    {
        token = null;
        if (!TagTokenArguments.TryParse(value, options, out var args) ||
            args.Count.HasValue || args.RawSeparator is not null)
            return false;

        token = new TagToken(in args);
        return true;
    }

    public void Prepare(in FileNameGenerationContext context)
    {
        var tags = context.Tags;
        var candidates = tags.Enumerate(_args.All);
        while (candidates.MoveNext())
        {
            if (!_args.Matches(candidates.Current.Tag)) continue;
            tags.Select(candidates.CurrentIndex, TokenIndex);
            return;
        }
    }

    public bool Append(ref FileNameBuilder builder, in FileNameGenerationContext context)
    {
        var selected = context.Tags.EnumerateSelected(TokenIndex);
        if (!selected.MoveNext()) return false;

        int start = builder.Length;
        if (_args.Wrap.Length == 2)
            builder.Append(_args.Wrap[0]);
        builder.AppendValidName(selected.Current.Tag);
        if (_args.Wrap.Length > 0)
            builder.Append(_args.Wrap[^1]);
        return builder.Length > start;
    }
}