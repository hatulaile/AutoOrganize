using System.IO;
using AutoOrganize.Library.Models;
using AutoOrganize.Models.MetadataNodes.Abstractions;

namespace AutoOrganize.Models.MetadataNodes.FileSystem;

public class SourceFileNode : MetadataTreeNodeBase, IFileNode, ISubheading
{
    public override string? Title { get; }

    public override MetadataNodeType NodeType => MetadataNodeType.File;

    public SourceFile File { get; }

    public string FullPath => File.FileInfo.FullName;

    public string Subheading { get; }

    public SourceFileNode(SourceFile file)
    {
        File = file;
        Subheading = file.FileInfo.Extension;
        Title = Path.GetFileNameWithoutExtension(file.FileInfo.Name);
    }
}