
/*===================================================================================
*
*   Copyright (c) Userware/OpenSilver.net
*
*   This file is part of the OpenSilver Runtime (https://opensilver.net), which is
*   licensed under the MIT license: https://opensource.org/licenses/MIT
*
*   As stated in the MIT license, "the above copyright notice and this permission
*   notice shall be included in all copies or substantial portions of the Software."
*
\*====================================================================================*/

using OpenSilver.Internal;
using System;
using System.Buffers;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace OpenSilver.Buffers;

internal struct JSBufferBuilder : IDisposable
{
    private const int DefaultCapacity = 256;

    private char[] _buffer;
    private int _length;

    public JSBufferBuilder()
    {
        _buffer = ArrayPool<char>.Shared.Rent(DefaultCapacity);
        _length = 0;
    }

    public JSBufferBuilder(int capacity)
    {
        _buffer = ArrayPool<char>.Shared.Rent(capacity);
        _length = 0;
    }

    public readonly Span<char> WrittenSpan => _buffer.AsSpan(0, _length);

    public readonly int Length => _length;

    public readonly int Capacity => _buffer.Length;

    public void Append(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        int newLength = _length + value.Length;
        if (newLength > Capacity)
        {
            EnsureCapacity(newLength);
        }

        value.CopyTo(_buffer.AsSpan(_length));

        _length = newLength;
    }

    public void Append(scoped ReadOnlySpan<char> value)
    {
        if (value.IsEmpty)
        {
            return;
        }

        int newLength = _length + value.Length;
        if (newLength > Capacity)
        {
            EnsureCapacity(newLength);
        }

        value.CopyTo(_buffer.AsSpan(_length));

        _length = newLength;
    }

    public void Append(bool value) => Append(value ? "true" : "false");

    public void AppendJavaScriptFormattable<T>(scoped T value) where T : IJavaScriptFormattable, allows ref struct
        => value.Write(new JSBufferWriter(ref this));

    public void AppendSpanFormattable<T>(T value, ReadOnlySpan<char> format = default) where T : ISpanFormattable
    {
        int charsWritten;
        while (!value.TryFormat(_buffer.AsSpan(_length), out charsWritten, format, CultureInfo.InvariantCulture))
        {
            Grow();
        }
        _length += charsWritten;
    }

    public void Append<T>(T value)
    {
        if (value is null)
        {
            return;
        }

        if (typeof(T) == typeof(bool))
        {
            Append(Unsafe.As<T, bool>(ref value));
            return;
        }

        if (value is IJavaScriptFormattable)
        {
            ((IJavaScriptFormattable)value).Write(new JSBufferWriter(ref this));
            return;
        }

        // Check first for IFormattable, even though we'll prefer to use ISpanFormattable, as the latter
        // requires the former.  For value types, it won't matter as the type checks devolve into
        // JIT-time constants.  For reference types, they're more likely to implement IFormattable
        // than they are to implement ISpanFormattable: if they don't implement either, we save an
        // interface check over first checking for ISpanFormattable and then for IFormattable, and
        // if it only implements IFormattable, we come out even: only if it implements both do we
        // end up paying for an extra interface check.
        string s;
        if (value is IFormattable)
        {
            if (value is ISpanFormattable)
            {
                int charsWritten;
                while (!((ISpanFormattable)value).TryFormat(_buffer.AsSpan(_length), out charsWritten, default, CultureInfo.InvariantCulture)) // constrained call avoiding boxing for value types
                {
                    Grow();
                }

                _length += charsWritten;
                return;
            }

            s = ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture); // constrained call avoiding boxing for value types
        }
        else
        {
            s = value.ToString();
        }

        if (s is not null)
        {
            Append(s);
        }
    }

    public void Dispose()
    {
        char[] toReturn = _buffer;

        _buffer = [];
        _length = 0;

        ArrayPool<char>.Shared.Return(toReturn);
    }

    internal string ToStringAndDispose()
    {
        string text = new(WrittenSpan);
        Dispose();
        return text;
    }

    internal void Clear() => _length = 0;

    private void Grow() => EnsureCapacity(Capacity + 1);

    private void EnsureCapacity(int minimum)
    {
        Debug.Assert(minimum > Capacity);

        int capacity = Capacity;
        int nextCapacity = capacity == 0 ? DefaultCapacity : 2 * capacity;

        if ((uint)nextCapacity > (uint)Array.MaxLength)
        {
            nextCapacity = Math.Max(capacity + 1, Array.MaxLength);
        }

        nextCapacity = Math.Max(nextCapacity, minimum);

        char[] newBuffer = ArrayPool<char>.Shared.Rent(nextCapacity);
        Array.Copy(_buffer, newBuffer, _length);

        char[] toReturn = _buffer;
        _buffer = newBuffer;

        ArrayPool<char>.Shared.Return(toReturn);
    }
}
