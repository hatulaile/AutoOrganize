using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Movie;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Tv;

namespace AutoOrganize.Library.Services.PathNameGenerators;

public interface IFileNameGenerator
{
    string GetTvSeriesFileName(SeriesMetadata seriesMetadata, ReadOnlySpan<char> pattern = default);

    string GetTvSeasonFileName(SeasonMetadata seasonMetadata, ReadOnlySpan<char> pattern = default);

    string GetTvEpisodeFileName(SourceFile sourceFile, EpisodeMetadata episodeMetadata,
        ReadOnlySpan<char> pattern = default);

    string GetMovieFileName(SourceFile sourceFile, MovieMetadata movieMetadata,
        ReadOnlySpan<char> pattern = default);

    string GetMovieFolderName(MovieMetadata movieMetadata, ReadOnlySpan<char> pattern = default);
}
