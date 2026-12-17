using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.NameParsers.Parsers;
using Microsoft.Extensions.Logging;

namespace AutoOrganize.Library.Services.NameParsers;

public sealed class NameParserService : INameParserService
{
    private readonly IEnumerable<INameParserStrategy> _strategies;
    private readonly ILogger<NameParserService> _logger;

    public NameParserService(IEnumerable<INameParserStrategy> strategies, ILogger<NameParserService> logger)
    {
        _strategies = strategies;
        _logger = logger;
    }

    public TResult Parse<TResult>(string fileName) where TResult : class, IParseResult<TResult> =>
        Parse<TResult>(new SourceFile(fileName));

    public TResult Parse<TResult>(SourceFile file) where TResult : class, IParseResult<TResult>
    {
        var result = TResult.Create(file);
        Append(result);
        return result;
    }

    public void Append<TResult>(TResult target) where TResult : class, IParseResult
    {
        _logger.LogDebug("开始解析文件名: {FilePath}", target.File.FileInfo.FullName);

        bool matched = false;
        foreach (var strategy in _strategies.OfType<INameParserStrategy<TResult>>())
        {
            matched = true;
            strategy.Append(target);
            _logger.LogDebug("解析策略 {ParserType} 执行后的结果: {@Result}", strategy.GetType().Name, target);
        }

        if (!matched) throw new InvalidOperationException($"未注册适用于 {typeof(TResult).Name} 的解析策略");
    }
}