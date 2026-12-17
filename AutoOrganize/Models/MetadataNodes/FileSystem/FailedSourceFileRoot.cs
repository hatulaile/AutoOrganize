using System;
using System.IO;
using AutoOrganize.Library.Models;
using AutoOrganize.Models.MetadataNodes.Abstractions;
using AutoOrganize.Models.Args;
using AutoOrganize.Utils;

namespace AutoOrganize.Models.MetadataNodes.FileSystem;

public sealed class FailedSourceFileRoot : MetadataTreeNodeBase
{
    public override string Title => "发生错误的文件列表";

    public override MetadataNodeType NodeType => MetadataNodeType.Directory;

    public override bool HasChildren => true;

    public FailedFileNode AddOrGetFailedMetadata(SourceFile file, Exception exception)
    {
        var failedFileMetadata = new FailedFileNode(file, exception);
        AddChild(failedFileMetadata);
        return failedFileMetadata;
    }

    public FailedFileNode AddOrGetFailedMetadata(FailedFileNode failedFileMetadata, Exception exception)
    {
        AddChild(failedFileMetadata);
        return failedFileMetadata;
    }

    public FailedFileNode AddFailedSourceFile(SourceFileNode node, Exception exception)
    {
        var failedFile = new FailedFileNode(node.File, exception);

        string? directoryName = node.File.FileInfo.DirectoryName;
        if (directoryName is null)
        {
            AddChild(failedFile);
            return failedFile;
        }

        FailedDirectoryNode? directory = GetChildren<FailedDirectoryNode>(
            x => PathUtils.IsSamePath(x.FullPath, directoryName));
        if (directory is null)
        {
            directory = new FailedDirectoryNode(directoryName);
            AddChild(directory);
        }

        directory.AddChild(failedFile);
        return failedFile;
    }

    public FailedFileNode AddOrGetFailedMetadata(SourceFile file, Exception exception, FileProcessArgs args)
    {
        string filePath = file.FileInfo.FullName;
        var failedFile = new FailedFileNode(file, exception);
        foreach (string path in args.FilesPaths)
        {
            if (!PathUtils.IsSubPath(path, filePath))
                continue;

            if (PathUtils.IsSamePath(path, filePath))
            {
                AddChild(failedFile);
                return failedFile;
            }

            string? directoryName = file.FileInfo.DirectoryName;
            if (directoryName is null)
            {
                AddChild(failedFile);
                return failedFile;
            }


            FailedDirectoryNode? directoryMetadata = AddOrGetFailedDirectoryMetadata(directoryName, args);
            if (directoryMetadata is null)
            {
                AddChild(failedFile);
                return failedFile;
            }

            directoryMetadata.AddChild(failedFile);
            return failedFile;
        }

        AddChild(failedFile);
        return failedFile;
    }

    public FailedDirectoryNode? AddOrGetFailedDirectoryMetadata(string directoryPath,
        FileProcessArgs args)
    {
        FailedDirectoryNode? failedDirectoryMetadataCache =
            GetChildren<FailedDirectoryNode, FailedDirectoryNode>(
                x => PathUtils.IsSamePath(x.FullPath, directoryPath),
                x => PathUtils.IsSubPath(x.FullPath, directoryPath));
        if (failedDirectoryMetadataCache is not null)
            return failedDirectoryMetadataCache;

        var failedDirectoryTreeMetadata = new FailedDirectoryNode(directoryPath);
        foreach (string filePath in args.FilesPaths)
        {
            if (!PathUtils.IsSamePath(filePath, directoryPath)) continue;
            AddChild(failedDirectoryTreeMetadata);
            return failedDirectoryTreeMetadata;
        }

        string? path = Path.GetDirectoryName(directoryPath);
        if (path is null || PathUtils.IsSamePath(path, directoryPath)) return null;
        FailedDirectoryNode? directoryTreeMetadata = AddOrGetFailedDirectoryMetadata(path, args);
        if (directoryTreeMetadata is null) return null;
        directoryTreeMetadata.AddChild(failedDirectoryTreeMetadata);
        return failedDirectoryTreeMetadata;
    }
}