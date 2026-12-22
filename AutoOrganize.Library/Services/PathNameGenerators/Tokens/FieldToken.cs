using AutoOrganize.Library.Services.Metadata.Models.Metadata.Abstractions;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Movie;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Tv;
using AutoOrganize.Library.Services.PathNameGenerators.Contexts;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal sealed class FieldToken : IFileNameToken<FileNameGenerationContext>, IFileNameToken<FolderNameGenerationContext>
{
    private readonly FileNameTokenType _type;
    private readonly int _padding;

    public FieldToken(FileNameTokenType type, int padding = 0)
    {
        _type = type;
        _padding = padding;
    }

    public bool Append(ref FileNameBuilder builder, in FileNameGenerationContext context) =>
        Append(ref builder, context.Metadata);

    public bool Append(ref FileNameBuilder builder, in FolderNameGenerationContext context) =>
        Append(ref builder, context.Metadata);

    private bool Append(ref FileNameBuilder builder, MetadataBase metadata)
    {
        int start = builder.Length;
        switch (_type)
        {
            case FileNameTokenType.SeasonNumber:
                if (GetSeason(metadata)?.SeasonNumber is { } season)
                    builder.AppendNumber(season, _padding);
                break;
            case FileNameTokenType.EpisodeNumber:
                if ((metadata as EpisodeMetadata)?.EpisodeNumber is { } episode)
                    builder.AppendNumber(episode, _padding);
                break;
            case FileNameTokenType.Year:
                if (metadata.AirDate is { } airDate)
                    builder.AppendNumber(airDate.Year);
                break;
            case FileNameTokenType.SeriesName:
                builder.AppendValidName(GetSeries(metadata)?.Name);
                break;
            case FileNameTokenType.SeriesOriginalName:
                builder.AppendValidName(GetSeries(metadata)?.OriginalName);
                break;
            case FileNameTokenType.SeasonName:
                builder.AppendValidName(GetSeason(metadata)?.Name);
                break;
            case FileNameTokenType.EpisodeName:
                builder.AppendValidName((metadata as EpisodeMetadata)?.Name);
                break;
            case FileNameTokenType.MovieName:
                builder.AppendValidName((metadata as MovieMetadata)?.Name);
                break;
            case FileNameTokenType.MovieOriginalName:
                builder.AppendValidName((metadata as MovieMetadata)?.OriginalName);
                break;
        }

        return builder.Length > start;
    }

    private static SeasonMetadata? GetSeason(MetadataBase metadata) =>
        metadata as SeasonMetadata ?? (metadata as EpisodeMetadata)?.Season;

    private static SeriesMetadata? GetSeries(MetadataBase metadata) =>
        metadata as SeriesMetadata ?? GetSeason(metadata)?.Series;
}
