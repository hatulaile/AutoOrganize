using System;
using AutoOrganize.Library.Models;
using AutoOrganize.Models.MetadataNodes.Abstractions;

namespace AutoOrganize.Models.MetadataNodes.FileSystem;

public sealed class FailedFileNode : MetadataTreeNodeBase, IFailedFile
{
    public SourceFile File { get; }

    public string FullPath => File.FileInfo.FullName;

    public override string? Title { get; }

    public override MetadataNodeType NodeType => MetadataNodeType.File;

    public Exception Exception { get; }

    public FailedFileNode(SourceFile file, Exception exception)
    {
        File = file;
        Title = file.FileInfo.Name;
        Exception = exception;
    }
}