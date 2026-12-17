using AutoOrganize.Library.Models;

namespace AutoOrganize.Models.MetadataNodes.Abstractions;

public interface IFileNode : IFileSystemNode
{
    SourceFile File { get; }
}