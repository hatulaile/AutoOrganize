using System;
using System.Diagnostics.CodeAnalysis;
using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Abstractions;

namespace AutoOrganize.Models;

public readonly struct FileMetadataProcessingResult
{
    public SourceFile File { get; }

    public MetadataBase? Metadata { get; }

    public Exception? Error { get; }

    [MemberNotNullWhen(true, nameof(Metadata))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    public FileMetadataProcessingResult(SourceFile file, Exception error)
    {
        File = file;
        Error = error;
        IsSuccess = false;
    }

    public FileMetadataProcessingResult(SourceFile file, MetadataBase metadata)
    {
        File = file;
        Metadata = metadata;
        IsSuccess = true;
    }
}