namespace AutoOrganize.Library.Services.PathNameGenerators.Contexts;

internal sealed class TagSelectionMap
{
    public const string INDEX_CHANNEL = "TAG";

    private readonly int _tagCount;
    private byte[] _states;

    public static TagSelectionMap Empty { get; } = new(0);

    public TagSelectionMap(int tagCount)
    {
        _tagCount = tagCount;
        _states = new byte[tagCount];
    }

    public bool IsConsumed(int index) => (_states[index] & 1) != 0;

    public void Consume(int index) => _states[index] |= 1;

    public bool IsSelected(int index, int tokenIndex)
    {
        int bitIndex = tokenIndex + 1;
        int position = GetPosition(index, bitIndex);
        return position < _states.Length && (_states[position] & GetMask(bitIndex)) != 0;
    }

    public void Select(int index, int tokenIndex)
    {
        int bitIndex = tokenIndex + 1;
        int position = GetPosition(index, bitIndex);
        if (position >= _states.Length) Grow(bitIndex);

        _states[position] |= GetMask(bitIndex);
        Consume(index);
    }

    private int GetPosition(int index, int bitIndex) => checked(bitIndex / 8 * _tagCount + index);

    private static byte GetMask(int bitIndex) => (byte)(1 << (bitIndex & 7));

    private void Grow(int bitIndex)
    {
        int required = checked(((bitIndex >> 3) + 1) * _tagCount);
        Array.Resize(ref _states, Math.Max(checked(_states.Length * 2), required));
    }
}
