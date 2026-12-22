using AutoOrganize.Library.Exceptions;
using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Movie;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Tv;
using AutoOrganize.Library.Services.PathNameGenerators.Contexts;
using AutoOrganize.Library.Services.PathNameGenerators.Patterns;
using AutoOrganize.Library.Utils;
using Microsoft.Extensions.Logging;

namespace AutoOrganize.Library.Services.PathNameGenerators;

public sealed class FileNameGenerator : IFileNameGenerator
{
    private const int INITIAL_CAPACITY = 256;

    public const string TV_SERIES_PATTERN = "{sn}.{year}";
    public const string TV_SEASON_PATTERN = "Season {s00}";
    public const string TV_EPISODE_PATTERN = "{sn}.S{s00}E{e00} - {en}.{ext}";
    public const string MOVIE_PATTERN = "{name}.{year}.{ext}";
    public const string MOVIE_FOLDER_PATTERN = "{name}.{year}";

    private readonly ILogger<FileNameGenerator> _logger;
    private readonly ParserOptions _options;
    private FileNamePattern<FolderNameGenerationContext>? _seriesPattern;
    private FileNamePattern<FolderNameGenerationContext>? _seasonPattern;
    private FileNamePattern<FileNameGenerationContext>? _episodePattern;
    private FileNamePattern<FileNameGenerationContext>? _moviePattern;
    private FileNamePattern<FolderNameGenerationContext>? _movieFolderPattern;

    public FileNameGenerator(ILogger<FileNameGenerator> logger, ParserOptions options)
    {
        _logger = logger;
        _options = options;
    }

    public string GetTvSeriesFileName(SeriesMetadata seriesMetadata, ReadOnlySpan<char> pattern = default)
    {
        if (pattern.IsEmpty)
            pattern = TV_SERIES_PATTERN;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("生成剧集名称: 模板={Pattern}, 名称={Name}, 原名={OriginalName}, 年份={Year}",
                pattern.ToString(), seriesMetadata.Name, seriesMetadata.OriginalName, seriesMetadata.AirDate?.Year);
        }

        string result = Generate(ref _seriesPattern, pattern, new FolderNameGenerationContext(seriesMetadata));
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

        if (seasonMetadata.SeasonNumber is null)
            throw new MetadataFieldNullException(nameof(SeasonMetadata), nameof(seasonMetadata.SeasonNumber));

        string result = Generate(ref _seasonPattern, pattern, new FolderNameGenerationContext(seasonMetadata));
        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("季度名称生成完成: {Result}", result);
        return result;
    }

    public string GetTvEpisodeFileName(SourceFile sourceFile, EpisodeMetadata episodeMetadata,
        ReadOnlySpan<char> pattern = default)
    {
        if (pattern.IsEmpty)
            pattern = TV_EPISODE_PATTERN;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "生成单集文件名: 模板={Pattern}, 源文件={SourceFile}, 剧集={SeriesName}, 季={SeasonNumber}, 集={EpisodeNumber}, 名称={EpisodeName}",
                pattern.ToString(), sourceFile.FileInfo.Name, episodeMetadata.Series?.Name,
                episodeMetadata.SeasonNumber,
                episodeMetadata.EpisodeNumber, episodeMetadata.Name);
        }

        if (episodeMetadata.SeasonNumber is null)
            throw new MetadataFieldNullException(nameof(EpisodeMetadata), nameof(episodeMetadata.SeasonNumber));

        if (episodeMetadata.EpisodeNumber is null)
            throw new MetadataFieldNullException(nameof(EpisodeMetadata), nameof(episodeMetadata.EpisodeNumber));

        string result = Generate(ref _episodePattern, pattern,
            new FileNameGenerationContext(sourceFile, episodeMetadata));
        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("单集文件名生成完成: {Result}", result);

        return result;
    }

    public string GetMovieFileName(SourceFile sourceFile, MovieMetadata movieMetadata,
        ReadOnlySpan<char> pattern = default)
    {
        if (pattern.IsEmpty)
            pattern = MOVIE_PATTERN;

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("生成电影文件名: 模板={Pattern}, 源文件={SourceFile}, 名称={Name}, 年份={Year}",
                pattern.ToString(), sourceFile.FileInfo.Name, movieMetadata.Name, movieMetadata.AirDate?.Year);
        }

        string result = Generate(ref _moviePattern, pattern, new FileNameGenerationContext(sourceFile, movieMetadata));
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

        string result = PathUtils.GetValidFileName(
            Generate(ref _movieFolderPattern, pattern, new FolderNameGenerationContext(movieMetadata)));
        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("电影目录名生成完成: {Result}", result);

        return result;
    }

    private string Generate<TContext>(ref FileNamePattern<TContext>? cached, ReadOnlySpan<char> text,
        in TContext context)
        where TContext : struct, IFileNameGenerationContext
    {
        var pattern = GetPattern(ref cached, text);
        var builder = new FileNameBuilder(stackalloc char[INITIAL_CAPACITY]);
        try
        {
            pattern.Append(ref builder, in context);
            return builder.ToString();
        }
        finally
        {
            builder.Dispose();
        }
    }

    private FileNamePattern<TContext> GetPattern<TContext>(ref FileNamePattern<TContext>? cached,
        ReadOnlySpan<char> text)
        where TContext : struct, IFileNameGenerationContext
    {
        var pattern = Volatile.Read(ref cached);
        if (pattern is not null && pattern.Matches(text))
            return pattern;

        pattern = FileNamePattern<TContext>.Parse(text, _options);
        Volatile.Write(ref cached, pattern);
        return pattern;
    }
}