using AutoOrganize.Library.Services.PathNameGenerators.Contexts;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal interface IFileNameToken<TContext> where TContext : struct, IFileNameGenerationContext
{
    bool Append(ref FileNameBuilder builder, in TContext context);
}
