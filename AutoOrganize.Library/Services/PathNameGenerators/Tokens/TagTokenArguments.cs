using System.Globalization;
using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.PathNameGenerators.Patterns;
using AutoOrganize.Library.Utils;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal struct TagTokenArguments
{
    private TagPattern? _include;
    private TagPattern? _exclude;

    public readonly bool HasFilter => _include is not null || _exclude is not null;

    public bool All { get; private set; }

    public bool IgnoreCase { get; private set; }

    public int? Count { get; private set; }

    public string? RawWrap { get; private set; }

    public readonly string Wrap => RawWrap ?? string.Empty;

    public string? RawSeparator { get; private set; }

    public readonly string Separator => RawSeparator ?? string.Empty;

    public static TagTokenArguments Parse(ReadOnlySpan<char> text, ParserOptions options)
    {
        var parts = FileNamePatternSyntax.Split(text, ':');
        parts.MoveNext();
        var pattern = parts.MoveNext() ? parts.Current : default;
        TagTokenArguments args = new TagTokenArguments();
        ReadOnlySpan<char> exclude = default;
        while (parts.MoveNext())
        {
            var argument = parts.Current;
            int equals = argument.IndexOf('=');
            string name = (equals < 0 ? argument : argument[..equals]).ToString().ToLowerInvariant();
            var value = equals < 0 ? default : argument[(equals + 1)..];
            switch (name)
            {
                case "a" or "all":
                    ValidateArgument("a", equals >= 0, args.All, flag: true);
                    args.All = true;
                    break;
                case "i" or "ignorecase":
                    ValidateArgument("i", equals >= 0, args.IgnoreCase, flag: true);
                    args.IgnoreCase = true;
                    break;
                case "c" or "count":
                    ValidateArgument("c", equals >= 0, args.Count.HasValue);
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int count) ||
                        count <= 0)
                        throw new FormatException("count 必须为正整数。");
                    args.Count = count;
                    break;
                case "x" or "exclude":
                    ValidateArgument("x", !value.IsEmpty, !exclude.IsEmpty);
                    exclude = value;
                    break;
                case "w" or "wrap":
                    ValidateArgument("w", equals >= 0, args.RawWrap is not null);
                    string wrap = ParseLiteral(value);
                    if (wrap.Length > 2) throw new FormatException("wrap 最多包含两个字符。");
                    args.RawWrap = wrap;
                    break;
                case "s" or "sep":
                    ValidateArgument("s", equals >= 0, args.RawSeparator is not null);
                    args.RawSeparator = ParseLiteral(value);
                    break;
                default:
                    throw new FormatException($"未知标签参数：{argument}。");
            }
        }

        if (!pattern.IsEmpty) args._include = TagPattern.Parse(pattern, args.IgnoreCase, options);
        if (!exclude.IsEmpty) args._exclude = TagPattern.Parse(exclude, args.IgnoreCase, options);
        return args;

        static void ValidateArgument(string name, bool hasValue, bool duplicate, bool flag = false)
        {
            if (flag == hasValue) throw new FormatException($"参数 {name} 的赋值格式错误。");
            if (duplicate) throw new FormatException($"参数 {name} 重复。");
        }

        static string ParseLiteral(ReadOnlySpan<char> value)
        {
            Span<char> buffer = stackalloc char[value.Length];
            int written = FileNamePatternSyntax.ReadLiteral(value, buffer);
            return IsValidLiteral(buffer[..written])
                ? buffer[..written].ToString()
                : throw new FormatException("包裹符或分隔符包含非法文件名字符。");
        }
    }

    public static bool TryParse(ReadOnlySpan<char> text, ParserOptions options, out TagTokenArguments args)
    {
        args = new TagTokenArguments();
        var parts = FileNamePatternSyntax.Split(text, ':');
        if (!parts.TryMoveNext(out _)) return false;
        var pattern = parts.TryMoveNext(out bool hasError) ? parts.Current : default;
        if (hasError) return false;

        ReadOnlySpan<char> exclude = default;
        while (parts.TryMoveNext(out hasError))
        {
            var argument = parts.Current;
            int equals = argument.IndexOf('=');
            string name = (equals < 0 ? argument : argument[..equals]).ToString().ToLowerInvariant();
            var value = equals < 0 ? default : argument[(equals + 1)..];
            switch (name)
            {
                case "a" or "all":
                    if (equals >= 0 || args.All)
                        return false;
                    args.All = true;
                    break;
                case "i" or "ignorecase":
                    if (equals >= 0 || args.IgnoreCase)
                        return false;
                    args.IgnoreCase = true;
                    break;
                case "c" or "count":
                    if (equals < 0 || args.Count.HasValue ||
                        !int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int count) ||
                        count <= 0)
                        return false;
                    args.Count = count;
                    break;
                case "x" or "exclude":
                    if (value.IsEmpty || !exclude.IsEmpty)
                        return false;
                    exclude = value;
                    break;
                case "w" or "wrap":
                    if (equals < 0 || args.RawWrap is not null ||
                        !TryParseLiteral(value, out string wrap) || wrap.Length > 2)
                        return false;
                    args.RawWrap = wrap;
                    break;
                case "s" or "sep":
                    if (equals < 0 || args.RawSeparator is not null ||
                        !TryParseLiteral(value, out string separator))
                        return false;
                    args.RawSeparator = separator;
                    break;
                default:
                    return false;
            }
        }

        if (hasError) return false;
        if (!pattern.IsEmpty && !TagPattern.TryParse(pattern, args.IgnoreCase, options, out args._include))
            return false;
        return exclude.IsEmpty || TagPattern.TryParse(exclude, args.IgnoreCase, options, out args._exclude);

        static bool TryParseLiteral(ReadOnlySpan<char> value, out string literal)
        {
            literal = string.Empty;
            Span<char> buffer = stackalloc char[value.Length];
            if (!FileNamePatternSyntax.TryReadLiteral(value, buffer, out int written) ||
                !IsValidLiteral(buffer[..written]))
                return false;
            literal = buffer[..written].ToString();
            return true;
        }
    }

    public readonly bool Matches(string value) =>
        !string.IsNullOrEmpty(value) && _include?.Matches(value) is not false && _exclude?.Matches(value) is not true;

    private static bool IsValidLiteral(ReadOnlySpan<char> value)
    {
        foreach (char character in value)
        {
            if (!PathUtils.IsValidFileNameCharacter(character)) return false;
        }

        return true;
    }
}