using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.PathNameGenerators.Contexts;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal sealed class TagsToken : IPreparableFileNameToken<FileNameGenerationContext>,
    IIndexedFileNameToken<FileNameGenerationContext>
{
    private readonly TagTokenArguments _args;

    private readonly HashSet<string>? _ignoreCase;

    public int PreparationPriority => _args.HasFilter ? 1 : 0;

    public string IndexChannel => TagSelectionMap.INDEX_CHANNEL;

    public int TokenIndex { get; set; }

    private TagsToken(in TagTokenArguments args)
    {
        _args = args;
        if (_args.IgnoreCase)
            _ignoreCase = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    public static TagsToken Parse(ReadOnlySpan<char> value, ParserOptions options)
    {
        var args = TagTokenArguments.Parse(value, options);
        return new TagsToken(in args);
    }

    public static bool TryParse(ReadOnlySpan<char> value, ParserOptions options,
        [NotNullWhen(true)] out TagsToken? token)
    {
        token = null;
        if (!TagTokenArguments.TryParse(value, options, out var args))
            return false;

        token = new TagsToken(in args);
        return true;
    }

    public void Prepare(in FileNameGenerationContext context)
    {
        var tags = context.Tags;
        int limit = Math.Min(tags.TotalCount, _args.Count ?? int.MaxValue);
        if (limit == 0) return;

        int[]? rented = null;
        Span<int> selected = stackalloc int[limit];
        int count = SelectTags(in tags, selected);
        foreach (int index in selected[..count])
        {
            tags.Select(index, TokenIndex);
        }

        if (rented is not null) ArrayPool<int>.Shared.Return(rented);
    }

    public bool Append(ref FileNameBuilder builder, in FileNameGenerationContext context)
    {
        int start = builder.Length;
        bool first = true;
        string wrap = _args.Wrap;
        string separator = _args.RawSeparator ?? wrap.Length switch
        {
            0 => " ",
            1 => wrap,
            _ => string.Empty
        };
        foreach (var tag in context.Tags.EnumerateSelected(TokenIndex))
        {
            if (!first)
            {
                builder.Append(separator);
                first = false;
            }
            if (wrap.Length == 2) builder.Append(wrap[0]);
            builder.AppendValidName(tag.Tag);
            if (wrap.Length == 2) builder.Append(wrap[^1]);
        }

        return builder.Length > start;
    }

    private int SelectTags(in FileNameGenerationContext.TagCollection tags, Span<int> selected)
    {
        _ignoreCase?.Clear();
        int count = 0;
        var candidates = tags.Enumerate(_args.All);
        while (candidates.MoveNext())
        {
            string value = candidates.Current.Tag;
            if (!_args.Matches(value)) continue;
            if (_ignoreCase is not null && !_ignoreCase.Add(value)) continue;
            selected[count++] = candidates.CurrentIndex;
            if (count == selected.Length)
                break;
        }

        return count;
    }
}