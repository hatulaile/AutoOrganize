namespace AutoOrganize.Library.Services.PathNameGenerators.Patterns;

internal readonly ref struct FileNamePatternSegment
{
    public ReadOnlySpan<char> RawText { get; }

    public ReadOnlySpan<char> Value { get; }

    public int Position { get; }

    public bool IsToken { get; }

    public FileNamePatternSegment(ReadOnlySpan<char> text, int position, bool isToken = false)
    {
        RawText = text;
        Position = position;
        Value = isToken ? text[1..^1] : text;
        IsToken = isToken;
    }
}