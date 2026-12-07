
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
using System.Runtime.CompilerServices;

namespace OpenSilver.Buffers;

internal readonly ref struct JSBufferWriter
{
    private readonly ref JSBufferBuilder _builder;

    public JSBufferWriter(ref JSBufferBuilder builder)
    {
        _builder = ref builder;
    }

    public void Write([InterpolatedStringHandlerArgument("")] ref WriteInterpolatedStringHandler handler)
    {
    }

    public void Write(string value) => _builder.Append(value);

    public void Write(scoped ReadOnlySpan<char> value) => _builder.Append(value);

    public void Write(bool value) => _builder.Append(value);

    public void WriteJavaScriptFormattable<T>(T value) where T : IJavaScriptFormattable, allows ref struct
        => _builder.AppendJavaScriptFormattable(value);

    public void WriteSpanFormattable<T>(T value, ReadOnlySpan<char> format = default) where T : ISpanFormattable
        => _builder.AppendSpanFormattable(value, format);

    public void Write<T>(T value) => _builder.Append(value);

    [InterpolatedStringHandler]
    public readonly ref struct WriteInterpolatedStringHandler
    {
        private readonly JSBufferWriter _writer;

        public WriteInterpolatedStringHandler(int literalLength, int formattedCount, JSBufferWriter writer)
        {
            _writer = writer;
        }

        public void AppendLiteral(string value) => _writer.Write(value);
        public void AppendFormatted(string value) => _writer.Write(value);
        public void AppendFormatted(scoped ReadOnlySpan<char> value) => _writer.Write(value);
        public void AppendFormatted<T>(T value) => _writer.Write(value);
        public void AppendFormatted(bool value) => _writer.Write(value);

        // ISpanFormattable overloads
        public void AppendFormatted(float value) => _writer.WriteSpanFormattable(value);
        public void AppendFormatted(double value) => _writer.WriteSpanFormattable(value);
        public void AppendFormatted(sbyte value) => _writer.WriteSpanFormattable(value);
        public void AppendFormatted(byte value) => _writer.WriteSpanFormattable(value);
        public void AppendFormatted(short value) => _writer.WriteSpanFormattable(value);
        public void AppendFormatted(ushort value) => _writer.WriteSpanFormattable(value);
        public void AppendFormatted(int value) => _writer.WriteSpanFormattable(value);
        public void AppendFormatted(uint value) => _writer.WriteSpanFormattable(value);
        public void AppendFormatted(long value) => _writer.WriteSpanFormattable(value);
        public void AppendFormatted(ulong value) => _writer.WriteSpanFormattable(value);

        // IJavaScriptFormattable overloads
        public void AppendFormatted<TState>(JSFormattable<TState> value) => _writer.WriteJavaScriptFormattable(value);
        public void AppendFormatted(HtmlElementReference value) => _writer.WriteJavaScriptFormattable(value);
    }
}
