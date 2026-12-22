using AutoOrganize.Library.Services.PathNameGenerators.Contexts;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal interface IIndexedFileNameToken<TContext> : IFileNameToken<TContext>
    where TContext : struct, IFileNameGenerationContext
{
    string IndexChannel { get; }

    int TokenIndex { set; }
}
