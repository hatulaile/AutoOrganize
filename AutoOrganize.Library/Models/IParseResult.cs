namespace AutoOrganize.Library.Models;

public interface IParseResult
{
    SourceFile File { get; }

    bool IsComplete(bool requireAll = false);
}

public interface IParseResult<out TResult> : IParseResult
    where TResult : class, IParseResult<TResult>
{
    static abstract TResult Create(SourceFile file);
}