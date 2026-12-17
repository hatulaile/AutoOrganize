using AutoOrganize.Library.Services.Metadata.Models.Metadata.Abstractions;

namespace AutoOrganize.Library.Models;

public readonly struct FileMetadataEntry
{
    public SourceFile File { get; }

    public MetadataBase Metadata { get; }

    public FileMetadataEntry(SourceFile file, MetadataBase metadata)
    {
        File = file;
        Metadata = metadata;
    }
}