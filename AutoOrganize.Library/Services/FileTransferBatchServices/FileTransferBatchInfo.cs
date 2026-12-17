using AutoOrganize.Library.Models;

namespace AutoOrganize.Library.Services.FileTransferBatchServices;

public readonly record struct FileTransferBatchInfo : IFileTransferBatchInfo
{
    public FileMetadataEntry Entry { get; }

    public string OutputPath { get; }

    public FileTransferBatchInfo(FileMetadataEntry entry, string outputPath)
    {
        Entry = entry;
        OutputPath = outputPath;
    }
}