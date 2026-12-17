using AutoOrganize.Library.Models;

namespace AutoOrganize.Library.Services.NameParsers.Parsers;

public interface INameParserStrategy;

public interface INameParserStrategy<in TResult> : INameParserStrategy where TResult : class, IParseResult
{
    void Append(TResult target);
}