using AutoOrganize.Library.Services.Metadata.Models.Metadata.Abstractions;

namespace AutoOrganize.Library.Services.PathNameGenerators.Contexts;

internal readonly struct FolderNameGenerationContext : IFileNameGenerationContext
{
    public MetadataBase Metadata { get; }

    public FolderNameGenerationContext(MetadataBase metadata)
    {
        Metadata = metadata;
    }
}
