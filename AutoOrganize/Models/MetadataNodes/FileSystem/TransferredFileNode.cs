using System.IO;
using AutoOrganize.Library.Models;
using AutoOrganize.Models.MetadataNodes.Abstractions;

namespace AutoOrganize.Models.MetadataNodes.FileSystem;

public sealed class TransferredFileNode : MetadataTreeNodeBase, ITransferredFileNode, ISubheading
{
    public override string? Title { get; }

    public override MetadataNodeType NodeType => MetadataNodeType.File;

    public string Subheading { get; }

    public SourceFile File { get; }

    public string FullPath => File.FileInfo.FullName;

    public string OutputPath { get; }

    public TransferredFileNode(SourceFile file, string outputPath)
    {
        File = file;
        Subheading = file.FileInfo.Extension;
        Title = Path.GetFileNameWithoutExtension(file.FileInfo.Name);
        OutputPath = outputPath;
    }
}