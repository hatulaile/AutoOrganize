namespace AutoOrganize.Library.Services.PathNameGenerators.Patterns;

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

        int start = remaining.IndexOf('{');
        if (start != 0)
        {
            int length = start < 0 ? remaining.Length : start;
            Current = new FileNamePatternSegment(remaining[..length], _position);
            _position += length;
        }
        else if (remaining.StartsWith("{{"))
        {
            Current = new FileNamePatternSegment(remaining[..1], _position);
            _position += 2;
        }
        else
        {
            int end = FindMatchingBrace(remaining);
            if (end < 0)
                throw new FormatException($"模板第 {_position + 1} 个字符：引号或花括号未闭合。");

            int length = end + 1;
            Current = new FileNamePatternSegment(remaining[..length], _position, isToken: true);
            _position += length;
        }

        return true;
    }

    private static int FindMatchingBrace(ReadOnlySpan<char> value)
    {
        int depth = 0;
        for (int i = 0; i < value.Length;)
        {
            int length = FileNamePatternSyntax.SkipProtected(value[i..]);
            switch (length)
            {
                case < 0: return -1;
                case > 0:
                    i += length;
                    continue;
            }

            switch (value[i])
            {
                case '{': depth++; break;
                case '}':
                    depth--;
                    if (depth == 0)
                        return i;
                    break;
            }

            i++;
        }

        return -1;
    }
}
