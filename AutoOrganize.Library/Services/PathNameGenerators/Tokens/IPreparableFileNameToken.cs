using AutoOrganize.Library.Services.PathNameGenerators.Contexts;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal interface IPreparableFileNameToken<TContext> : IFileNameToken<TContext>
    where TContext : struct, IFileNameGenerationContext
{
    int PreparationPriority { get; }

    void Prepare(in TContext context);
}
