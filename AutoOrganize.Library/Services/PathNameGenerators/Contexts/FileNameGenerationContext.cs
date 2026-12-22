using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Abstractions;

namespace AutoOrganize.Library.Services.PathNameGenerators.Contexts;

internal readonly struct FileNameGenerationContext : IFileNameGenerationContext
{
    public SourceFile File { get; }

    public MetadataBase Metadata { get; }

    public TagCollection Tags { get; }

    public FileNameGenerationContext(SourceFile file, MetadataBase metadata)
    {
        File = file;
        Metadata = metadata;
        Tags = new TagCollection(file.AdditionalInfo?.Tags ?? []);
    }

    public readonly struct TagCollection
    {
        private readonly IReadOnlyList<FileNameTag> _tags;

        private readonly TagSelectionMap _selections;

        public int TotalCount => _tags.Count;

        public FileNameTag this[int index] => _tags[index];

        public TagCollection(IReadOnlyList<FileNameTag> tags)
        {
            _tags = tags;
            _selections = tags.Count == 0 ? TagSelectionMap.Empty : new TagSelectionMap(tags.Count);
        }

        public void Consume(int index) => _selections.Consume(index);

        public void Select(int index, int tokenIndex) => _selections.Select(index, tokenIndex);

        public Enumerator Enumerate(bool includeConsumed = false) =>
            new(this, includeConsumed);

        public Enumerator EnumerateSelected(int tokenIndex) =>
            new(this, true, tokenIndex);

        public IEnumerable<(int index, FileNameTag)> Index(bool includeConsumed = false)
        {
            var enumerator = Enumerate(includeConsumed);
            while (enumerator.MoveNext()) yield return (enumerator.CurrentIndex, enumerator.Current);
        }

        public struct Enumerator
        {
            private readonly TagCollection _tags;
            private readonly bool _includeConsumed;
            private readonly int _tokenIndex;
            private int _index;

            public readonly FileNameTag Current => _tags[_index];

            internal readonly int CurrentIndex => _index;

            internal Enumerator(TagCollection tags, bool includeConsumed, int tokenIndex = -1)
            {
                _tags = tags;
                _includeConsumed = includeConsumed;
                _tokenIndex = tokenIndex;
                _index = -1;
            }

            public readonly Enumerator GetEnumerator() => this;

            public bool MoveNext()
            {
                while (++_index < _tags.TotalCount)
                {
                    if (_tokenIndex >= 0
                            ? _tags._selections.IsSelected(_index, _tokenIndex)
                            : _includeConsumed || !_tags._selections.IsConsumed(_index))
                        return true;
                }

                return false;
            }
        }
    }
}