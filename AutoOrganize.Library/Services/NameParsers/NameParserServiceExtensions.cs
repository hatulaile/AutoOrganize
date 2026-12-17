using AutoOrganize.Library.Models;

namespace AutoOrganize.Library.Services.NameParsers;

public static class NameParserServiceExtensions
{
    extension(INameParserService nameParser)
    {
        public TvParseResult ParseTv(string filePath) =>
            nameParser.Parse<TvParseResult>(filePath);

        public TvParseResult ParseTv(SourceFile file) =>
            nameParser.Parse<TvParseResult>(file);

        public MovieParseResult ParseMovie(string filePath) =>
            nameParser.Parse<MovieParseResult>(filePath);

        public MovieParseResult ParseMovie(SourceFile file) =>
            nameParser.Parse<MovieParseResult>(file);
    }
}