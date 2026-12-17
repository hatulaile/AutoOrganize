using AutoOrganize.Library.Models;

namespace AutoOrganize.Library.Services.NameParsers;

public interface INameParserService
{
    TResult Parse<TResult>(string fileName) where TResult : class, IParseResult<TResult>;

    TResult Parse<TResult>(SourceFile file) where TResult : class, IParseResult<TResult>;

    void Append<TResult>(TResult target) where TResult : class, IParseResult;
}