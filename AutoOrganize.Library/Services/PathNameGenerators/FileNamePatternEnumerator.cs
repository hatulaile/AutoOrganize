namespace AutoOrganize.Library.Services.PathNameGenerators;

internal ref struct FileNamePatternEnumerator
{
    private readonly ReadOnlySpan<char> _pattern;

    private int _position;

    public FileNamePatternSegment Current { get; private set; }

    public FileNamePatternEnumerator(ReadOnlySpan<char> pattern)
    {
        _pattern = pattern;
    }

    public readonly FileNamePatternEnumerator GetEnumerator() => new(_pattern);

    public bool MoveNext()
    {
        var remaining = _pattern[_position..];
        if (remaining.IsEmpty)
            return false;

        int startIndex = remaining.IndexOf('{');
        if (startIndex == 0)
        {
            int endIndex = remaining.IndexOf('}');
            if (endIndex != -1)
            {
                Current = new FileNamePatternSegment(remaining[1..endIndex], isToken: true);
                _position += endIndex + 1;
                return true;
            }
        }

        int length = startIndex > 0 ? startIndex : remaining.Length;
        Current = new FileNamePatternSegment(remaining[..length], isToken: false);
        _position += length;
        return true;
    }
}