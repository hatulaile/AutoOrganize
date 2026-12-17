using System.Text.RegularExpressions;
using AutoOrganize.Library.Models;

namespace AutoOrganize.Library.Services.NameParsers.Parsers;

public sealed class MoviePathParser : INameParserStrategy<MovieParseResult>
{
    private readonly ParserOptions _options;

    public MoviePathParser(ParserOptions options)
    {
        _options = options;
    }

    public void Append(MovieParseResult target)
    {
        AppendInternal(target.File.FileInfo.Name, target, true);
        DirectoryInfo? parent = target.File.FileInfo.Directory;
        for (int i = 0; i < _options.MaxNestingLevel; i++)
        {
            if (parent is null || target.IsComplete(requireAll: true)) break;
            AppendInternal(parent.Name, target, false);
            parent = parent.Parent;
        }
    }

    private void AppendInternal(string name, MovieParseResult target, bool isFile)
    {
        foreach (Regex seasonRegex in _options.YearRegexes)
        {
            var match = seasonRegex.Matches(name).LastOrDefault();
            if (match is null) continue;
            if (!int.TryParse(match.Groups["year"].Value, out int i))
                continue;

            target.Year ??= i;
            name = name.Remove(match.Index, match.Length);
            break;
        }

        if (isFile) name = Path.GetFileNameWithoutExtension(name);

        if (string.IsNullOrWhiteSpace(target.Title))
            target.Title = CleanTitle(name);
    }

    private string CleanTitle(string title)
    {
        title = _options.CleanTitleRegex.Aggregate(title, (current, regex) => regex.Replace(current, string.Empty));

        title = title
            .Replace('.', ' ').Replace('-', ' ').Replace('_', ' ')
            .Replace('[', ' ').Replace(']', ' ')
            .Replace('(', ' ').Replace(')', ' ').Trim();
        int index = title.IndexOf("  ", StringComparison.Ordinal);
        if (index >= 0) title = title.Remove(index).Trim();
        return title;
    }
}