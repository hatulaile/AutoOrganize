using AutoOrganize.Library.Models;

namespace AutoOrganize.Library.Services.FileTransferBatchServices;

public readonly record struct FileTransferBatchErrorInfo : IFileTransferBatchInfo
{
    public FileMetadataEntry Entry { get; }

    public string? OutputPath { get; }

    public Exception Exception { get; }

    public FileTransferBatchErrorInfo(FileMetadataEntry entry, string? outputPath, Exception exception)
    {
        Entry = entry;
        OutputPath = outputPath;
        Exception = exception;
    }
}