using System.Diagnostics.CodeAnalysis;
using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.PathNameGenerators.Contexts;
using AutoOrganize.Library.Services.PathNameGenerators.Tokens;

namespace AutoOrganize.Library.Services.PathNameGenerators.Patterns;

internal sealed class FileNamePattern<TContext>
    where TContext : struct, IFileNameGenerationContext
{
    private readonly string _text;
    private readonly IFileNameToken<TContext>[] _tokens;
    private readonly IPreparableFileNameToken<TContext>[] _preparableTokens;

    private FileNamePattern(string text, IFileNameToken<TContext>[] tokens)
    {
        _text = text;
        _tokens = tokens;
        AssignTokenIndices(tokens);
        _preparableTokens =
        [
            .. tokens.OfType<IPreparableFileNameToken<TContext>>()
                .OrderByDescending(token => token.PreparationPriority)
        ];
    }

    public static FileNamePattern<TContext> Parse(ReadOnlySpan<char> text, ParserOptions options)
    {
        List<IFileNameToken<TContext>> tokens = [];
        foreach (var segment in new FileNamePatternEnumerator(text))
        {
            try
            {
                tokens.Add(ParseToken(in segment, options));
            }
            catch (FormatException e)
            {
                throw new FormatException($"模板第 {segment.Position + 1} 个字符：{e.Message}", e);
            }
        }

        return new FileNamePattern<TContext>(text.ToString(), [.. tokens]);
    }

    public static bool TryParse(ReadOnlySpan<char> text, ParserOptions options,
        [NotNullWhen(true)] out FileNamePattern<TContext>? pattern)
    {
        pattern = null;
        List<IFileNameToken<TContext>> tokens = [];
        try
        {
            foreach (var segment in new FileNamePatternEnumerator(text))
            {
                if (!TryParseToken(in segment, options, out var token))
                    return false;
                tokens.Add(token);
            }
        }
        catch (FormatException)
        {
            return false;
        }

        pattern = new FileNamePattern<TContext>(text.ToString(), [.. tokens]);
        return true;
    }

    public void Append(ref FileNameBuilder builder, in TContext context)
    {
        foreach (var token in _preparableTokens)
            token.Prepare(in context);

        foreach (var token in _tokens)
            token.Append(ref builder, in context);
    }

    public bool Matches(ReadOnlySpan<char> text) => text.SequenceEqual(_text);

    private static void AssignTokenIndices(IFileNameToken<TContext>[] tokens)
    {
        Dictionary<string, int>? channels = null;
        foreach (var token in tokens)
        {
            if (token is not IIndexedFileNameToken<TContext> indexed) continue;

            channels ??= new Dictionary<string, int>(StringComparer.Ordinal);
            string channel = indexed.IndexChannel;
            channels.TryGetValue(channel, out int index);
            indexed.TokenIndex = index;
            channels[channel] = index + 1;
        }
    }

    private static IFileNameToken<TContext> ParseToken(in FileNamePatternSegment segment, ParserOptions options)
    {
        var type = Identify(in segment);
        IFileNameToken<FileNameGenerationContext> fileToken;
        switch (type)
        {
            case FileNameTokenType.Unknown:
            case FileNameTokenType.Literal:
                return new LiteralToken<TContext>(segment.RawText);
            case FileNameTokenType.Tag:
                fileToken = TagToken.Parse(segment.Value, options);
                break;
            case FileNameTokenType.Tags:
                fileToken = TagsToken.Parse(segment.Value, options);
                break;
            case FileNameTokenType.FileName:
            case FileNameTokenType.Extension:
                fileToken = new FileFieldToken(type);
                break;
            case FileNameTokenType.SeriesName:
            case FileNameTokenType.SeriesOriginalName:
            case FileNameTokenType.SeasonName:
            case FileNameTokenType.EpisodeName:
            case FileNameTokenType.SeasonNumber:
            case FileNameTokenType.EpisodeNumber:
            case FileNameTokenType.MovieName:
            case FileNameTokenType.MovieOriginalName:
            case FileNameTokenType.Year:
            default:
                fileToken = new FieldToken(type, segment.Value.Length - 1);
                break;
        }

        return fileToken as IFileNameToken<TContext>
            ?? throw new FormatException($"当前模板不支持 {segment.RawText}。");
    }

    private static bool TryParseToken(in FileNamePatternSegment segment, ParserOptions options,
        [NotNullWhen(true)] out IFileNameToken<TContext>? token)
    {
        token = null;
        var type = Identify(in segment);
        IFileNameToken<FileNameGenerationContext> fileToken;
        switch (type)
        {
            case FileNameTokenType.Unknown:
            case FileNameTokenType.Literal:
                token = new LiteralToken<TContext>(segment.RawText);
                return true;
            case FileNameTokenType.Tag:
                if (!TagToken.TryParse(segment.Value, options, out var tag))
                    return false;
                fileToken = tag;
                break;
            case FileNameTokenType.Tags:
                if (!TagsToken.TryParse(segment.Value, options, out var tags))
                    return false;
                fileToken = tags;
                break;
            case FileNameTokenType.FileName:
            case FileNameTokenType.Extension:
                fileToken = new FileFieldToken(type);
                break;
            case FileNameTokenType.SeriesName:
            case FileNameTokenType.SeriesOriginalName:
            case FileNameTokenType.SeasonName:
            case FileNameTokenType.EpisodeName:
            case FileNameTokenType.SeasonNumber:
            case FileNameTokenType.EpisodeNumber:
            case FileNameTokenType.MovieName:
            case FileNameTokenType.MovieOriginalName:
            case FileNameTokenType.Year:
            default:
                fileToken = new FieldToken(type, segment.Value.Length - 1);
                break;
        }

        token = fileToken as IFileNameToken<TContext>;
        return token is not null;
    }

    private static FileNameTokenType Identify(in FileNamePatternSegment segment)
    {
        var value = segment.Value;
        if (!segment.IsToken) return FileNameTokenType.Literal;
        if (value.Equals("sn", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.SeriesName;
        if (value.Equals("son", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.SeriesOriginalName;
        if (value.Equals("snn", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.SeasonName;
        if (value.Equals("en", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.EpisodeName;
        if (value.Equals("name", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.MovieName;
        if (value.Equals("oname", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.MovieOriginalName;
        if (value.Equals("year", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.Year;
        if (value.Equals("fn", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.FileName;
        if (value.Equals("ext", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.Extension;

        int colon = value.IndexOf(':');
        var head = colon < 0 ? value : value[..colon];
        if (head.Equals("tag", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.Tag;
        if (head.Equals("tags", StringComparison.OrdinalIgnoreCase)) return FileNameTokenType.Tags;

        if (value.IsEmpty || value[1..].ContainsAnyExcept('0')) return FileNameTokenType.Unknown;
        return value[0] switch
        {
            's' or 'S' => FileNameTokenType.SeasonNumber,
            'e' or 'E' => FileNameTokenType.EpisodeNumber,
            _ => FileNameTokenType.Unknown
        };
    }
}