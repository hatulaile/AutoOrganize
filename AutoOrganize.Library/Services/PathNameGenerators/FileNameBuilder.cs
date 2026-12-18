using System.Buffers;
using System.Globalization;
using AutoOrganize.Library.Utils;

namespace AutoOrganize.Library.Services.PathNameGenerators;

internal ref struct FileNameBuilder : IDisposable
{
    private Span<char> _buffer;

    private char[]? _rentedBuffer;

    public int Length { get; private set; }

    public readonly ReadOnlySpan<char> Buffer => _buffer[..Length];

    public FileNameBuilder(Span<char> buffer)
    {
        _buffer = buffer;
    }

    public void Append(char value)
    {
        EnsureCapacity(1);
        UnsafeAppend(value);
    }

    public void Append(scoped ReadOnlySpan<char> value)
    {
        EnsureCapacity(value.Length);
        UnsafeAppend(value);
    }

    public void Append(Func<Span<char>, int> writer, int sizeHint)
    {
        Advance(writer(GetDestination(sizeHint)));
    }

    public void Append<TState>(Func<Span<char>, TState, int> writer, int sizeHint, scoped TState state)
        where TState : allows ref struct
    {
        Advance(writer(GetDestination(sizeHint), state));
    }

    public bool TryAppend(TryWriter writer, int sizeHint)
    {
        if (!writer(GetDestination(sizeHint), out int written))
            return false;

        Advance(written);
        return true;
    }

    public bool TryAppend<TState>(TryWriter<TState> writer, int sizeHint, scoped TState state)
        where TState : allows ref struct
    {
        if (!writer(GetDestination(sizeHint), state, out int written))
            return false;

        Advance(written);
        return true;
    }

    public void AppendValidName(scoped ReadOnlySpan<char> value)
    {
        EnsureCapacity(value.Length);
        PathUtils.TryGetValidFileName(value, _buffer[Length..], ' ', out int written);
        Length += written;
    }

    public void AppendNumber(int value, int padding = 0)
    {
        Span<char> digits = stackalloc char[11];
        if (!value.TryFormat(digits, out int written, provider: CultureInfo.InvariantCulture))
            throw new InvalidOperationException();

        digits = digits[..written];
        bool negative = value < 0;
        if (negative)
            digits = digits[1..];

        int zeros = padding > digits.Length ? padding - digits.Length : 0;
        EnsureCapacity(checked(written + zeros));

        if (negative)
            UnsafeAppend('-');

        if (zeros > 0)
            UnsafeFill('0', zeros);

        UnsafeAppend(digits);
    }

    public readonly override string ToString() => Buffer.ToString();

    public void Dispose()
    {
        if (_rentedBuffer is not null)
            ArrayPool<char>.Shared.Return(_rentedBuffer);

        this = default;
    }

    private Span<char> GetDestination(int sizeHint)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sizeHint);
        EnsureCapacity(sizeHint);
        return _buffer[Length..];
    }

    private void Advance(int written)
    {
        if (written < 0 || written > _buffer.Length - Length)
            throw new InvalidOperationException("回调返回的写入长度超出了可写范围。");

        Length += written;
    }

    private void EnsureCapacity(int additionalLength)
    {
        if (additionalLength <= _buffer.Length - Length)
            return;

        int required = checked(Length + additionalLength);
        int capacity = Math.Max(required, (int)Math.Min(_buffer.Length * 2L, Array.MaxLength));
        char[] buffer = ArrayPool<char>.Shared.Rent(capacity);
        Buffer.CopyTo(buffer);

        if (_rentedBuffer is not null) ArrayPool<char>.Shared.Return(_rentedBuffer);
        _rentedBuffer = buffer;
        _buffer = buffer;
    }

    private void UnsafeAppend(char value)
    {
        _buffer[Length++] = value;
    }

    private void UnsafeAppend(scoped ReadOnlySpan<char> value)
    {
        value.CopyTo(_buffer[Length..]);
        Length += value.Length;
    }

    private void UnsafeFill(char value, int length)
    {
        _buffer.Slice(Length, length).Fill(value);
        Length += length;
    }

    public delegate bool TryWriter(Span<char> destination, out int written);

    public delegate bool TryWriter<in TState>(Span<char> destination, TState state, out int written)
        where TState : allows ref struct;
}