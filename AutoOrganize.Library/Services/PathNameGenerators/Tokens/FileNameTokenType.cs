namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal enum FileNameTokenType
{
    Unknown,
    Literal,
    SeriesName,
    SeriesOriginalName,
    SeasonName,
    EpisodeName,
    SeasonNumber,
    EpisodeNumber,
    MovieName,
    MovieOriginalName,
    Year,
    FileName,
    Extension,
    Tag,
    Tags
}