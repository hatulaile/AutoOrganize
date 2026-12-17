namespace AutoOrganize.Library.Models;

public readonly struct FileNameTag : IEquatable<FileNameTag>
{
    public string Tag { get; }

    public FileNameTag(string tag)
    {
        Tag = tag;
    }

    public bool Equals(FileNameTag other) =>
        string.Equals(Tag, other.Tag, StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object? obj) => obj is FileNameTag other && Equals(other);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Tag ?? string.Empty);

    public static bool operator ==(FileNameTag left, FileNameTag right) => left.Equals(right);

    public static bool operator !=(FileNameTag left, FileNameTag right) => !left.Equals(right);
}