namespace AutoOrganize.Library.Models;

public sealed class SourceFile
{
    public FileInfo FileInfo { get; }

    public FileAdditionalInfo? AdditionalInfo { get; private set; }

    public SourceFile(string fullPath) : this(new FileInfo(fullPath))
    {
    }

    public SourceFile(FileInfo fileInfo)
    {
        FileInfo = fileInfo;
    }

    public void AddTags(params Span<FileNameTag> tags)
    {
        AdditionalInfo ??= new FileAdditionalInfo();
        AdditionalInfo.AddTags(tags);
    }

    public void AddTags(IEnumerable<FileNameTag> tags)
    {
        AdditionalInfo ??= new FileAdditionalInfo();
        AdditionalInfo.AddTags(tags);
    }
}