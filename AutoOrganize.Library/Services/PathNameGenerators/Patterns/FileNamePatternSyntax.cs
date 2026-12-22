namespace AutoOrganize.Library.Services.PathNameGenerators.Patterns;

internal static class FileNamePatternSyntax
{
    public static int SkipProtected(ReadOnlySpan<char> value)
    {
        if (value.IsEmpty)
            return 0;

        if (value[0] == '\\')
            return value.Length >= 2 ? 2 : -1;

        if (value.Length < 2 || value[0] is not ('@' or '$') || value[1] != '"')
            return 0;

        for (int i = 2; i < value.Length; i++)
        {
            if (value[i] != '"') continue;
            if (i + 1 == value.Length || value[i + 1] != '"') return i + 1;
            i++;
        }

        return -1;
    }

    public static FileNamePatternSplitEnumerator Split(ReadOnlySpan<char> value, char separator) =>
        new(value, separator);

    public static int ReadLiteral(ReadOnlySpan<char> value, Span<char> destination)
    {
        if (TryReadLiteral(value, destination, out int written)) return written;
        if (value.StartsWith("@\"") && SkipProtected(value) != value.Length)
            throw new FormatException("带引号的匹配项格式错误。");
        throw new ArgumentException("目标缓冲区不足。", nameof(destination));
    }

    public static int Unquote(ReadOnlySpan<char> value, Span<char> destination)
    {
        if (TryUnquote(value, destination, out int written)) return written;
        if (value.Length < 3 || SkipProtected(value) != value.Length)
            throw new FormatException("带引号的匹配项格式错误。");
        throw new ArgumentException("目标缓冲区不足。", nameof(destination));
    }

    public static bool TryReadLiteral(ReadOnlySpan<char> value, Span<char> destination, out int written)
    {
        return value.StartsWith("@\"")
            ? TryUnquote(value, destination, out written)
            : TryUnescape(value, destination, '\\', out written);
    }

    public static bool TryUnquote(ReadOnlySpan<char> value, Span<char> destination, out int written)
    {
        written = 0;
        if (value.Length < 3 || SkipProtected(value) != value.Length)
            return false;
        return TryUnescape(value[2..^1], destination, '"', out written);
    }

    private static bool TryUnescape(ReadOnlySpan<char> value, Span<char> destination, char escape, out int written)
    {
        written = 0;
        if (destination.Length < value.Length) return false;

        if (!value.Contains(escape))
        {
            value.CopyTo(destination);
            written = value.Length;
            return true;
        }

        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] == escape && i + 1 < value.Length &&
                (escape == '"' || ":;{}\\@$#".Contains(value[i + 1])))
                i++;
            destination[written++] = value[i];
        }

        return true;
    }
}
