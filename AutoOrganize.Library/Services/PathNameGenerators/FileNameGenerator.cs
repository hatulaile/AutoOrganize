using AutoOrganize.Library.Exceptions;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Movie;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Tv;
using AutoOrganize.Library.Utils;
using Microsoft.Extensions.Logging;

namespace AutoOrganize.Library.Services.PathNameGenerators;

public sealed class FileNameGenerator : IFileNameGenerator
{
    private const int INITIAL_CAPACITY = 256;

    private readonly ILogger<FileNameGenerator> _logger;
    public const string TV_SERIES_PATTERN = "{sn}.{year}";
    public const string TV_SEASON_PATTERN = "Season {s00}";
    public const string TV_EPISODE_PATTERN = "{sn}.S{s00}E{e00} - {en}.{ext}";
    public const string MOVIE_PATTERN = "{name}.{year}.{ext}";
    public const string MOVIE_FOLDER_PATTERN = "{name}.{year}";

    public string GetTvSeriesFileName(SeriesMetadata seriesMetadata, ReadOnlySpan<char> pattern = default)
    {
        if (pattern.IsEmpty)
            pattern = TV_SERIES_PATTERN;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("生成剧集名称: 模板={Pattern}, 名称={Name}, 原名={OriginalName}, 年份={Year}",
                pattern.ToString(), seriesMetadata.Name, seriesMetadata.OriginalName, seriesMetadata.AirDate?.Year);
        }

        var name = seriesMetadata.Name.AsSpan();
        var originalName = seriesMetadata.OriginalName.AsSpan();

        using var builder = new FileNameBuilder(stackalloc char[INITIAL_CAPACITY]);
        foreach (var segment in new FileNamePatternEnumerator(pattern))
        {
            if (!segment.IsToken)
                builder.Append(segment.Value);
            else if (segment.Matches("sn"))
                builder.AppendValidName(name);
            else if (segment.Matches("son"))
                builder.AppendValidName(originalName);
            else if (segment.Matches("year") && seriesMetadata.AirDate is { } date)
                builder.AppendNumber(date.Year);
        }

        string result = builder.ToString();
        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("剧集名称生成完成: {Result}", result);

        return result;
    }

    public string GetTvSeasonFileName(SeasonMetadata seasonMetadata, ReadOnlySpan<char> pattern = default)
    {
        if (pattern.IsEmpty)
            pattern = TV_SEASON_PATTERN;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("生成季度名称: 模板={Pattern}, 剧集={SeriesName}, 季={SeasonNumber}, 名称={SeasonName}, 年份={Year}",
                pattern.ToString(), seasonMetadata.Series?.Name, seasonMetadata.SeasonNumber, seasonMetadata.Name,
                seasonMetadata.AirDate?.Year);
        }

        if (seasonMetadata.SeasonNumber is not { } seasonNumber)
            throw new MetadataFieldNullException(nameof(SeasonMetadata), nameof(seasonMetadata.SeasonNumber));

        var name = seasonMetadata.Name.AsSpan();
        ReadOnlySpan<char> seriesName = seasonMetadata.Series?.Name is null ? [] : seasonMetadata.Series.Name.AsSpan();
        ReadOnlySpan<char> seriesOriginalName =
            seasonMetadata.Series?.OriginalName is null ? [] : seasonMetadata.Series.OriginalName.AsSpan();

        using var builder = new FileNameBuilder(stackalloc char[INITIAL_CAPACITY]);
        foreach (var segment in new FileNamePatternEnumerator(pattern))
        {
            if (!segment.IsToken)
                builder.Append(segment.Value);
            else if (segment.Matches("sn"))
                builder.AppendValidName(seriesName);
            else if (segment.Matches("son"))
                builder.AppendValidName(seriesOriginalName);
            else if (segment.Matches("snn"))
                builder.AppendValidName(name);
            else if (segment.Matches("year") && seasonMetadata.AirDate is { } date)
                builder.AppendNumber(date.Year);
            else if (segment.TryGetZeroPaddedCount("s", out int count))
                builder.AppendNumber(seasonNumber, count);
        }

        string result = builder.ToString();
        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("季度名称生成完成: {Result}", result);
        return result;
    }

    public string GetTvEpisodeFileName(string path, EpisodeMetadata episodeMetadata,
        ReadOnlySpan<char> pattern = default)
    {
        if (pattern.IsEmpty)
            pattern = TV_EPISODE_PATTERN;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "生成单集文件名: 模板={Pattern}, 源文件={SourceFile}, 剧集={SeriesName}, 季={SeasonNumber}, 集={EpisodeNumber}, 名称={EpisodeName}",
                pattern.ToString(), Path.GetFileName(path), episodeMetadata.Series?.Name, episodeMetadata.SeasonNumber,
                episodeMetadata.EpisodeNumber, episodeMetadata.Name);
        }

        if (episodeMetadata.SeasonNumber is not { } seasonNumber)
            throw new MetadataFieldNullException(nameof(EpisodeMetadata), nameof(seasonNumber));

        if (episodeMetadata.EpisodeNumber is not { } episodeNumber)
            throw new MetadataFieldNullException(nameof(EpisodeMetadata), nameof(episodeNumber));

        ReadOnlySpan<char> seriesName =
            episodeMetadata.Series?.Name is null ? [] : episodeMetadata.Series.Name.AsSpan();
        ReadOnlySpan<char> seriesOriginalName =
            episodeMetadata.Series?.OriginalName is null ? [] : episodeMetadata.Series.OriginalName.AsSpan();
        ReadOnlySpan<char> seasonName =
            episodeMetadata.Season?.Name is null ? [] : episodeMetadata.Season.Name.AsSpan();
        ReadOnlySpan<char> name = episodeMetadata.Name;
        ReadOnlySpan<char> ext = Path.GetExtension(path).TrimStart('.');
        ReadOnlySpan<char> fileName = Path.GetFileNameWithoutExtension(path);

        using var builder = new FileNameBuilder(stackalloc char[INITIAL_CAPACITY]);
        foreach (var segment in new FileNamePatternEnumerator(pattern))
        {
            if (!segment.IsToken)
                builder.Append(segment.Value);
            else if (segment.Matches("sn"))
                builder.AppendValidName(seriesName);
            else if (segment.Matches("son"))
                builder.AppendValidName(seriesOriginalName);
            else if (segment.Matches("snn"))
                builder.AppendValidName(seasonName);
            else if (segment.Matches("en"))
                builder.AppendValidName(name);
            else if (segment.Matches("fn"))
                builder.AppendValidName(fileName);
            else if (segment.Matches("ext"))
                builder.AppendValidName(ext);
            else if (segment.Matches("year") && episodeMetadata.AirDate is { } date)
                builder.AppendNumber(date.Year);
            else if (segment.TryGetZeroPaddedCount("s", out int count))
                builder.AppendNumber(seasonNumber, count);
            else if (segment.TryGetZeroPaddedCount("e", out count))
                builder.AppendNumber(episodeNumber, count);
        }

        string result = builder.ToString();
        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("单集文件名生成完成: {Result}", result);

        return result;
    }

    public string GetMovieFileName(string path, MovieMetadata movieMetadata, ReadOnlySpan<char> pattern = default)
    {
        if (pattern.IsEmpty)
            pattern = MOVIE_PATTERN;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("生成电影文件名: 模板={Pattern}, 源文件={SourceFile}, 名称={Name}, 年份={Year}",
                pattern.ToString(), Path.GetFileName(path), movieMetadata.Name, movieMetadata.AirDate?.Year);
        }

        ReadOnlySpan<char> name = movieMetadata.Name is null ? [] : movieMetadata.Name.AsSpan();
        ReadOnlySpan<char> originalName = movieMetadata.OriginalName is null ? [] : movieMetadata.OriginalName.AsSpan();
        ReadOnlySpan<char> fileName = Path.GetFileNameWithoutExtension(path);
        ReadOnlySpan<char> ext = Path.GetExtension(path).TrimStart('.');

        using var builder = new FileNameBuilder(stackalloc char[INITIAL_CAPACITY]);
        foreach (var segment in new FileNamePatternEnumerator(pattern))
        {
            if (!segment.IsToken)
                builder.Append(segment.Value);
            else if (segment.Matches("name"))
                builder.AppendValidName(name);
            else if (segment.Matches("oname"))
                builder.AppendValidName(originalName);
            else if (segment.Matches("year") && movieMetadata.AirDate is { } date)
                builder.AppendNumber(date.Year);
            else if (segment.Matches("fn"))
                builder.AppendValidName(fileName);
            else if (segment.Matches("ext"))
                builder.AppendValidName(ext);
        }

        string result = builder.ToString();
        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("电影文件名生成完成: {Result}", result);

        return result;
    }

    public string GetMovieFolderName(MovieMetadata movieMetadata, ReadOnlySpan<char> pattern = default)
    {
        if (pattern.IsEmpty)
            pattern = MOVIE_FOLDER_PATTERN;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("生成电影目录名: 模板={Pattern}, 名称={Name}, 原名={OriginalName}, 年份={Year}",
                pattern.ToString(), movieMetadata.Name, movieMetadata.OriginalName, movieMetadata.AirDate?.Year);
        }

        ReadOnlySpan<char> name = movieMetadata.Name is null ? [] : movieMetadata.Name;
        ReadOnlySpan<char> originalName = movieMetadata.OriginalName is null ? [] : movieMetadata.OriginalName;

        using var builder = new FileNameBuilder(stackalloc char[INITIAL_CAPACITY]);
        foreach (var segment in new FileNamePatternEnumerator(pattern))
        {
            if (!segment.IsToken)
                builder.Append(segment.Value);
            else if (segment.Matches("name"))
                builder.AppendValidName(name);
            else if (segment.Matches("oname"))
                builder.AppendValidName(originalName);
            else if (segment.Matches("year") && movieMetadata.AirDate is { } date)
                builder.AppendNumber(date.Year);
        }

        string result = PathUtils.GetValidFileName(builder.ToString());
        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("电影目录名生成完成: {Result}", result);

        return result;
    }

    public FileNameGenerator(ILogger<FileNameGenerator> logger)
    {
        _logger = logger;
    }
}