using System.Diagnostics.CodeAnalysis;

namespace AutoOrganize.Library.Models;

public sealed class TvParseResult : IParseResult<TvParseResult>
{
    public SourceFile File { get; }

    public string? Title { get; set; }

    public int? Year { get; set; }

    public int? Season { get; set; }

    public int? Episode { get; set; }

    private TvParseResult(SourceFile file)
    {
        File = file;
    }

    [MemberNotNullWhen(true, nameof(Title), nameof(Episode))]
    public bool IsComplete(bool requireAll = false)
    {
        if (string.IsNullOrWhiteSpace(Title) || Episode is null)
            return false;

        return !requireAll || (Season.HasValue && Year.HasValue);
    }

    static TvParseResult IParseResult<TvParseResult>.Create(SourceFile file) => new(file);
}