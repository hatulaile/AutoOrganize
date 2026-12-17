using System;
using System.IO;
using AutoOrganize.Library.Models;
using AutoOrganize.Models.MetadataNodes.Abstractions;

namespace AutoOrganize.Models.MetadataNodes.FileSystem;

public sealed class FailedTransferFileNode : MetadataTreeNodeBase, ITransferredFileNode, ISubheading, IFailedFile
{
    public SourceFile File { get; }

    public string FullPath => File.FileInfo.FullName;

    public override string? Title { get; }

    public override MetadataNodeType NodeType => MetadataNodeType.File;

    public string Subheading { get; }

    public string? OutputPath { get; }

    public Exception Exception { get; }

    public FailedTransferFileNode(SourceFile file, string? outputPath, Exception exception)
    {
        File = file;
        Subheading = file.FileInfo.Extension;
        Title = Path.GetFileNameWithoutExtension(file.FileInfo.Name);
        OutputPath = outputPath;
        Exception = exception;
    }
}