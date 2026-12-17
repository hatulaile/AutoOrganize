using System.Text.RegularExpressions;
using AutoOrganize.Library.Models;

namespace AutoOrganize.Library.Services.NameParsers.Parsers;

public sealed class TvPathParser : INameParserStrategy<TvParseResult>
{
    private readonly ParserOptions _options;

    public TvPathParser(ParserOptions options)
    {
        _options = options;
    }

    public void Append(TvParseResult target)
    {
        AppendInternal(Path.GetFileName(target.File.FileInfo.Name), target, true);

        DirectoryInfo? parent = target.File.FileInfo.Directory;
        for (int i = 0; i < _options.MaxNestingLevel; i++)
        {
            if (parent is null || target.IsComplete(requireAll: true)) break;
            AppendInternal(parent.Name, target, false);
            parent = parent.Parent;
        }
    }

    private void AppendInternal(string directoryPath, TvParseResult target, bool isFile)
    {
        foreach (Regex seasonRegex in _options.SeasonRegexes)
        {
            var match = seasonRegex.Matches(directoryPath).LastOrDefault();
            if (match is null)
                continue;
            if (!int.TryParse(match.Groups["season"].Value, out int i))
                continue;

            target.Season ??= i;
            directoryPath = directoryPath.Remove(match.Index, match.Length);
            break;
        }

        foreach (Regex seasonRegex in _options.EpisodeRegexes)
        {
            var match = seasonRegex.Matches(directoryPath).LastOrDefault();
            if (match is null)
                continue;

            if (!int.TryParse(match.Groups["episode"].Value, out int i))
                continue;

            target.Episode ??= i;
            directoryPath = directoryPath.Remove(match.Index, match.Length);
            break;
        }

        foreach (Regex seasonRegex in _options.YearRegexes)
        {
            var match = seasonRegex.Matches(directoryPath).LastOrDefault();
            if (match is null)
                continue;
            if (!int.TryParse(match.Groups["year"].Value, out int i))
                continue;

            target.Year ??= i;
            directoryPath = directoryPath.Remove(match.Index, match.Length);
            break;
        }

        if (isFile)
        {
            directoryPath = Path.GetFileNameWithoutExtension(directoryPath);
            ExtractTags(directoryPath, target.File);
        }

        if (string.IsNullOrWhiteSpace(target.Title))
            target.Title = CleanTitle(directoryPath);
    }

    private static void ExtractTags(string fileName, SourceFile file)
    {
        foreach (var match in ParserOptions.FileNameTagRegex.EnumerateMatches(fileName))
        {
            var tag = fileName.AsSpan(match.Index, match.Length);
            var value = tag[1..^1].Trim();
            if (value.IsEmpty)
                continue;

            file.AddTags(new FileNameTag(value.ToString()));
        }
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