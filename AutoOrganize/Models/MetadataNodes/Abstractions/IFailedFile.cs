using System;

namespace AutoOrganize.Models.MetadataNodes.Abstractions;

public interface IFailedFile : IFailedNode, IFileNode
{
    Exception Exception { get; }
}