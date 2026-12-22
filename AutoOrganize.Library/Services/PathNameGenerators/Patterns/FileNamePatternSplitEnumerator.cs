namespace AutoOrganize.Library.Services.PathNameGenerators.Patterns;

internal ref struct FileNamePatternSplitEnumerator
{
    private readonly char _separator;
    private ReadOnlySpan<char> _remaining;
    private bool _completed;

    public ReadOnlySpan<char> Current { get; private set; }

    public FileNamePatternSplitEnumerator(ReadOnlySpan<char> value, char separator)
    {
        _remaining = value;
        _separator = separator;
    }

    public readonly FileNamePatternSplitEnumerator GetEnumerator() => this;

    public bool MoveNext()
    {
        bool hasNext = TryMoveNext(out bool hasError);
        if (hasError) throw new FormatException("引号未闭合或转义不完整。");
        return hasNext;
    }

    public bool TryMoveNext(out bool hasError)
    {
        hasError = false;
        Current = default;
        if (_completed) return false;

        for (int i = 0; i < _remaining.Length;)
        {
            int length = FileNamePatternSyntax.SkipProtected(_remaining[i..]);
            if (length < 0)
            {
                _completed = true;
                hasError = true;
                return false;
            }

            if (length > 0)
            {
                i += length;
                continue;
            }

            if (_remaining[i] == _separator)
            {
                Current = _remaining[..i];
                _remaining = _remaining[(i + 1)..];
                return true;
            }

            i++;
        }

        Current = _remaining;
        _completed = true;
        return true;
    }
}
