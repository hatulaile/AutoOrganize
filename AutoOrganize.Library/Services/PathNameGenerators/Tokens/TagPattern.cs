using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.PathNameGenerators.Patterns;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal sealed class TagPattern
{
    private readonly HashSet<string> _values;
    private readonly List<Regex> _regexes;

    private TagPattern(bool ignoreCase)
    {
        _values = new HashSet<string>(ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        _regexes = [];
    }

    public static TagPattern Parse(ReadOnlySpan<char> pattern, bool ignoreCase, ParserOptions options)
    {
        var result = new TagPattern(ignoreCase);
        var regexOptions = RegexOptions.CultureInvariant;
        if (ignoreCase) regexOptions |= RegexOptions.IgnoreCase;

        foreach (var item in FileNamePatternSyntax.Split(pattern, ';'))
        {
            if (!item.StartsWith("#"))
            {
                result.Add(item, regexOptions);
                continue;
            }

            string name = item[1..].ToString();
            if (!options.TagRules.TryGetValue(name, out string? rule))
                throw new FormatException($"未定义标签规则 {item}。");

            foreach (var value in FileNamePatternSyntax.Split(rule, ';'))
                result.Add(value, regexOptions);
        }

        return result;
    }

    public static bool TryParse(ReadOnlySpan<char> pattern, bool ignoreCase, ParserOptions options,
        [NotNullWhen(true)] out TagPattern? result)
    {
        result = null;
        var candidate = new TagPattern(ignoreCase);
        var regexOptions = RegexOptions.CultureInvariant;
        if (ignoreCase) regexOptions |= RegexOptions.IgnoreCase;

        var items = FileNamePatternSyntax.Split(pattern, ';');
        bool hasError;
        while (items.TryMoveNext(out hasError))
        {
            var item = items.Current;
            if (!item.StartsWith("#"))
            {
                if (!candidate.TryAdd(item, regexOptions)) return false;
                continue;
            }

            if (!options.TagRules.TryGetValue(item[1..].ToString(), out string? rule))
                return false;

            var values = FileNamePatternSyntax.Split(rule, ';');
            while (values.TryMoveNext(out hasError))
            {
                if (!candidate.TryAdd(values.Current, regexOptions)) return false;
            }

            if (hasError) return false;
        }

        if (hasError) return false;
        result = candidate;
        return true;
    }

    public bool Matches(string value)
    {
        if (_values.Contains(value))
            return true;

        foreach (var regex in _regexes)
        {
            if (regex.IsMatch(value))
                return true;
        }

        return false;
    }

    private void Add(ReadOnlySpan<char> value, RegexOptions options)
    {
        if (value.Length == 0)
            throw new FormatException("标签匹配项不能为空。");

        Span<char> buffer = stackalloc char[value.Length];
        if (!value.StartsWith("$\"", StringComparison.Ordinal))
        {
            int written = FileNamePatternSyntax.ReadLiteral(value, buffer);
            _values.Add(buffer[..written].ToString());
            return;
        }

        try
        {
            int written = FileNamePatternSyntax.Unquote(value, buffer);
            _regexes.Add(new Regex(buffer[..written].ToString(), options, TimeSpan.FromMilliseconds(100)));
        }
        catch (RegexParseException e)
        {
            throw new FormatException($"正则表达式无效：{e.Message}", e);
        }
    }

    private bool TryAdd(ReadOnlySpan<char> value, RegexOptions options)
    {
        if (value.Length == 0)
            return false;

        Span<char> buffer = stackalloc char[value.Length];
        if (!value.StartsWith("$\"", StringComparison.Ordinal))
        {
            if (!FileNamePatternSyntax.TryReadLiteral(value, buffer, out int written))
                return false;
            _values.Add(buffer[..written].ToString());
            return true;
        }

        if (!FileNamePatternSyntax.TryUnquote(value, buffer, out int length))
            return false;

        try
        {
            _regexes.Add(new Regex(buffer[..length].ToString(), options, TimeSpan.FromMilliseconds(100)));
            return true;
        }
        catch (RegexParseException)
        {
            return false;
        }
    }
}
