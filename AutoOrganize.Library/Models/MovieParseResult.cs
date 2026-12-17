using System.Diagnostics.CodeAnalysis;

namespace AutoOrganize.Library.Models;

public sealed class MovieParseResult : IParseResult<MovieParseResult>
{
    public SourceFile File { get; }

    public string? Title { get; internal set; }

    public int? Year { get; internal set; }

    private MovieParseResult(SourceFile file)
    {
        File = file;
    }

    [MemberNotNullWhen(true, nameof(Title))]
    public bool IsComplete(bool requireAll = false)
    {
        return !string.IsNullOrWhiteSpace(Title) && (!requireAll || Year.HasValue);
    }

    static MovieParseResult IParseResult<MovieParseResult>.Create(SourceFile file) => new(file);
}