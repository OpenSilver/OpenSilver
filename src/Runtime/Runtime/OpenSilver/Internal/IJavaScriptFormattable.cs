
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

using CSHTML5.Internal;
using OpenSilver.Buffers;
using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace OpenSilver.Internal;

internal interface IJavaScriptFormattable
{
    void Write(JSBufferWriter writer);
}

internal readonly struct JSFormattable<TState> : IJavaScriptFormattable
{
    private readonly TState _state;
    private readonly Action<TState, JSBufferWriter> _writeDelegate;

    internal JSFormattable(TState state, Action<TState, JSBufferWriter> writeDelegate)
    {
        _state = state;
        _writeDelegate = writeDelegate;
    }

    public override string ToString() => ToString(256);

    internal string ToString(int initialBufferCapacity)
    {
        var buffer = new JSBufferBuilder(initialBufferCapacity);
        buffer.AppendJavaScriptFormattable(this);
        return buffer.ToStringAndDispose();
    }

    void IJavaScriptFormattable.Write(JSBufferWriter writer)
    {
        Debug.Assert(_writeDelegate is not null);
        _writeDelegate(_state, writer);
    }
}

internal static class CSS
{
    internal static JSFormattable<Color> HexColor(Color color) => new(color, WriteHexColor);

    internal static JSFormattable<Color> HexColor(Color color, double opacity)
        => HexColor(Color.FromArgb((byte)Math.Round(Math.Clamp(opacity, 0.0, 1.0) * color.A), color.R, color.G, color.B));

    internal static JSFormattable<Color> HexColor(SolidColorBrush brush) => HexColor(brush.Color, brush.Opacity);

    internal static JSFormattable<(GradientBrush Gradient, DependencyObject Parent)> Gradient(GradientBrush gradient, DependencyObject parent)
        => new((gradient, parent), WriteGradient);

    internal static JSFormattable<Matrix> Matrix(Matrix matrix) => new(matrix, WriteMatrix);

    internal static JSFormattable<Matrix> Matrix(Transform transform)
    {
        if (transform is null || Transform.IsIdentityTransform(transform))
        {
            return Matrix(System.Windows.Media.Matrix.Identity);
        }
        else
        {
            return Matrix(transform.Matrix);
        }
    }

    internal static JSFormattable<Matrix3D> Matrix3D(Matrix3D matrix) => new(matrix, WriteMatrix3D);

    internal static JSFormattable<double> Px(double length) => new(length, WritePx);

    internal static JSFormattable<double> Em(double length) => new(length, WriteEm);

    internal static JSFormattable<string> SvgUrl(string uid) => new(uid, WriteSvgUrl);

    private static void WriteHexColor(Color color, JSBufferWriter writer)
    {
        Span<char> buffer = stackalloc char[9];
        buffer[0] = '#';
        WriteHexByte(buffer.Slice(1), color.R);
        WriteHexByte(buffer.Slice(3), color.G);
        WriteHexByte(buffer.Slice(5), color.B);

        if (color.A == 0xFF)
        {
            writer.Write(buffer.Slice(0, 7));
        }
        else
        {
            WriteHexByte(buffer.Slice(7), color.A);
            writer.Write(buffer);
        }

        static void WriteHexByte(Span<char> destination, byte value)
        {
            const string HexDigits = "0123456789ABCDEF";
            destination[0] = HexDigits[value >> 4];
            destination[1] = HexDigits[value & 0xF];
        }
    }

    private static void WriteGradient((GradientBrush Gradient, DependencyObject Parent) state, JSBufferWriter writer)
    {
        state.Gradient.Write(writer, state.Parent);
    }

    private static void WriteMatrix(Matrix matrix, JSBufferWriter writer)
    {
        if (matrix.IsIdentity)
        {
            return;
        }

        double m11 = Math.Round(matrix.M11, 4);
        double m12 = Math.Round(matrix.M12, 4);
        double m21 = Math.Round(matrix.M21, 4);
        double m22 = Math.Round(matrix.M22, 4);
        double offsetX = Math.Round(matrix.OffsetX, 4);
        double offsetY = Math.Round(matrix.OffsetY, 4);

        writer.Write($"matrix({m11},{m12},{m21},{m22},{offsetX},{offsetY})");
    }

    private static void WriteMatrix3D(Matrix3D matrix, JSBufferWriter writer)
    {
        double m11 = matrix.M11;
        double m12 = matrix.M12;
        double m13 = matrix.M13;
        double m14 = matrix.M14;
        double m21 = matrix.M21;
        double m22 = matrix.M22;
        double m23 = matrix.M23;
        double m24 = matrix.M24;
        double m31 = matrix.M31;
        double m32 = matrix.M32;
        double m33 = matrix.M33;
        double m34 = matrix.M34;
        double offsetX = matrix.OffsetX;
        double offsetY = matrix.OffsetY;
        double offsetZ = matrix.OffsetZ;
        double m44 = matrix.M44;

        writer.Write($"matrix3d({m11},{m12},{m13},{m14},{m21},{m22},{m23},{m24},{m31},{m32},{m33},{m34},{offsetX},{offsetY},{offsetZ},{m44})");
    }

    private static void WritePx(double length, JSBufferWriter writer) => writer.Write($"{length}px");

    private static void WriteEm(double length, JSBufferWriter writer) => writer.Write($"{length}em");

    private static void WriteSvgUrl(string uid, JSBufferWriter writer) => writer.Write($"url(#{uid})");
}

internal static class JS
{
    internal static JSFormattable<string> Escape(string value) => new(value, WriteStringEscaped);

    internal static JSFormattable<object> Any(object value) => new(value, WriteAny);

    private static void WriteStringEscaped(string value, JSBufferWriter writer)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        int len = value.Length;
        for (int i = 0; i < len; i++)
        {
            char c = value[i];
            switch (c)
            {
                case '\\':
                case '"':
                case '`':
                case '/':
                    writer.WriteSpanFormattable('\\');
                    writer.WriteSpanFormattable(c);
                    break;
                case '\b':
                    writer.Write("\\b");
                    break;
                case '\t':
                    writer.Write("\\t");
                    break;
                case '\n':
                    writer.Write("\\n");
                    break;
                case '\f':
                    writer.Write("\\f");
                    break;
                case '\r':
                    writer.Write("\\r");
                    break;
                default:
                    if (c < ' ')
                    {
                        writer.Write("\\u");
                        writer.WriteSpanFormattable((int)c, "x4");
                    }
                    else
                    {
                        writer.WriteSpanFormattable(c);
                    }
                    break;
            }
        }
    }

    private static void WriteAny(object value, JSBufferWriter writer)
    {
        if (value is null)
        {
            writer.Write("null");
            return;
        }

        if (value is Delegate d)
        {
            value = JavaScriptCallback.Create(d);
        }

        switch (value)
        {
            case IJavaScriptReference jsConvertible:
                writer.WriteJavaScriptFormattable(jsConvertible);
                break;

            case string str:
                writer.Write($"\"{Escape(str)}\"");
                break;

            case bool b:
                writer.Write(b);
                break;

            case char c:
                writer.Write($"\"{Escape(c.ToString())}\"");
                break;

            case ISpanFormattable spanFormattable:
                writer.WriteSpanFormattable(spanFormattable);
                break;

            case IFormattable formattable:
                writer.Write(formattable.ToString(null, CultureInfo.InvariantCulture));
                break;

            default:
                writer.Write($"\"{Escape(value.ToString())}\"");
                break;
        }
    }
}
