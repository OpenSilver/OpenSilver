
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
using System.Threading;

namespace OpenSilver.Buffers;

internal sealed class JSBuffer
{
    private const int DefaultCapacity = 2 * 1024 * 1024;
    private static readonly string NewLine = Features.Interop.UseNewLineSeparator ? ";\n" : ";";

    private readonly Lock _lock;
    private JSBufferBuilder _builder;

    public JSBuffer(bool isThreadSafe)
    {
        _builder = new JSBufferBuilder(DefaultCapacity);
        _lock = isThreadSafe ? new Lock() : null;
    }

    public Span<char> WrittenSpan => _builder.WrittenSpan;

    public int Length => _builder.Length;

    public int Capacity => _builder.Capacity;

    public void EnterLock() => _lock?.Enter();

    public void ExitLock() => _lock?.Exit();

    public void AppendLine() => _builder.Append(NewLine);

    public void AppendLine(string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            Append(value);
        }

        AppendLine();
    }

    public void Append(string value) => _builder.Append(value);

    public void Append(scoped ReadOnlySpan<char> value) => _builder.Append(value);

    public void Append(bool value) => _builder.Append(value);

    public void AppendJavaScriptFormattable<T>(T value) where T : IJavaScriptFormattable
        => _builder.AppendJavaScriptFormattable(value);

    public void AppendSpanFormattable<T>(T value, ReadOnlySpan<char> format = default) where T : ISpanFormattable
        => _builder.AppendSpanFormattable(value, format);

    public void Append<T>(T value) => _builder.Append(value);

    public void Clear() => _builder.Clear();

    public string ToStringAndClear()
    {
        string text = new(_builder.WrittenSpan);
        Clear();
        return text;
    }

    internal JSBufferWriter GetWriter() => new(ref _builder);
}
