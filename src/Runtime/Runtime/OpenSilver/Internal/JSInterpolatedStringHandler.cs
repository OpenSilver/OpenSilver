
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

using OpenSilver.Buffers;
using System;
using System.Runtime.CompilerServices;

namespace OpenSilver.Internal;

[InterpolatedStringHandler]
internal ref struct JSInterpolatedStringHandler
{
    private const int GuessedLengthPerHole = 11;
    private const int MinimumArrayPoolLength = 256;

    private JSBufferBuilder _builder;

    public JSInterpolatedStringHandler(int literalLength, int formattedCount)
    {
        _builder = new JSBufferBuilder(GetDefaultLength(literalLength, formattedCount));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetDefaultLength(int literalLength, int formattedCount) =>
       Math.Max(MinimumArrayPoolLength, literalLength + (formattedCount * GuessedLengthPerHole));

    public string ToStringAndClear() => _builder.ToStringAndDispose();

    public void AppendLiteral(string value) => _builder.Append(value);
    public void AppendFormatted(string value) => _builder.Append(value);
    public void AppendFormatted(scoped ReadOnlySpan<char> value) => _builder.Append(value);
    public void AppendFormatted<T>(T value) => _builder.Append(value);
    public void AppendFormatted(bool value) => _builder.Append(value);

    // ISpanFormattable overloads
    public void AppendFormatted(float value) => _builder.AppendSpanFormattable(value);
    public void AppendFormatted(double value) => _builder.AppendSpanFormattable(value);
    public void AppendFormatted(sbyte value) => _builder.AppendSpanFormattable(value);
    public void AppendFormatted(byte value) => _builder.AppendSpanFormattable(value);
    public void AppendFormatted(short value) => _builder.AppendSpanFormattable(value);
    public void AppendFormatted(ushort value) => _builder.AppendSpanFormattable(value);
    public void AppendFormatted(int value) => _builder.AppendSpanFormattable(value);
    public void AppendFormatted(uint value) => _builder.AppendSpanFormattable(value);
    public void AppendFormatted(long value) => _builder.AppendSpanFormattable(value);
    public void AppendFormatted(ulong value) => _builder.AppendSpanFormattable(value);

    // IJavaScriptFormattable overloads
    public void AppendFormatted<TState>(JSFormattable<TState> value) => _builder.AppendJavaScriptFormattable(value);
    public void AppendFormatted(HtmlElementReference value) => _builder.AppendJavaScriptFormattable(value);
}
