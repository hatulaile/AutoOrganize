namespace AutoOrganize.Library.Models;

public sealed class FileAdditionalInfo
{
    private readonly List<FileNameTag> _tags = [];

    public IReadOnlyList<FileNameTag> Tags => _tags;

    internal void AddTags(params Span<FileNameTag> tags)
    {
        foreach (FileNameTag tag in tags)
        {
            if (!_tags.Contains(tag))
                _tags.Add(tag);
        }
    }

    internal void AddTags(IEnumerable<FileNameTag> tags)
    {
        foreach (FileNameTag tag in tags)
        {
            if (!_tags.Contains(tag))
                _tags.Add(tag);
        }
    }
}