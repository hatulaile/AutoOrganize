namespace AutoOrganize.Library.Services.PathNameGenerators;

internal readonly ref struct FileNamePatternSegment
{
    public ReadOnlySpan<char> Value { get; }

    public bool IsToken { get; }

    public FileNamePatternSegment(ReadOnlySpan<char> value, bool isToken)
    {
        Value = value;
        IsToken = isToken;
    }

    public bool Matches(ReadOnlySpan<char> token) =>
        IsToken && Value.Equals(token, StringComparison.OrdinalIgnoreCase);

    public bool TryGetZeroPaddedCount(ReadOnlySpan<char> token, out int count)
    {
        if (!IsToken || !Value.StartsWith(token, StringComparison.OrdinalIgnoreCase))
        {
            count = 0;
            return false;
        }

        count = Value.Length - token.Length;
        return true;
    }
}