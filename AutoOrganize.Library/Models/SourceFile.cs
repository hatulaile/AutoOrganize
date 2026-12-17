namespace AutoOrganize.Library.Models;

public sealed class SourceFile
{
    public FileInfo FileInfo { get; }

    public SourceFile(string fullPath) : this(new FileInfo(fullPath))
    {
    }

    public SourceFile(FileInfo fileInfo)
    {
        FileInfo = fileInfo;
    }
}