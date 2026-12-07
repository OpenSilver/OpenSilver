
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

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace OpenSilver.Internal.Media;

/// <summary>
/// Transform the figures collection into a SVG Path according to :
/// https://developer.mozilla.org/en-US/docs/Web/SVG/Attribute/d
/// </summary>
internal sealed class StringStreamGeometryContext : CapacityStreamGeometryContext
{
    private readonly IFormatProvider _formatProvider;
    private char[] _buffer;
    private int _length;

    private int _figuresCount;
    private bool _isClosed;
    private bool _isFigureOpened;

    public StringStreamGeometryContext(IFormatProvider formatProvider)
    {
        _formatProvider = formatProvider;
        _buffer = ArrayPool<char>.Shared.Rent(512);
    }

    public override void BeginFigure(Point startPoint, bool isFilled, bool isClosed)
    {
        ThrowIfDisposed();

        // Don't forget to close out the previous segment/figure
        FinishFigure();

        _isClosed = isClosed;
        _isFigureOpened = true;

        Append("M", _figuresCount > 0);
        AppendPoint(startPoint);

        _figuresCount++;
    }

    public override void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc, SweepDirection sweepDirection, bool isStroked, bool isSmoothJoin)
    {
        ThrowIfDisposed();
        VerifyFigure();

        Append("A");
        Append(size.Width);
        Append(size.Height);
        Append(rotationAngle);
        Append(isLargeArc ? "1" : "0");
        Append(sweepDirection == SweepDirection.Clockwise ? "1" : "0");
        AppendPoint(point);
    }

    public override void LineTo(Point point, bool isStroked, bool isSmoothJoin)
    {
        ThrowIfDisposed();
        VerifyFigure();

        Append("L");
        AppendPoint(point);
    }

    public override void BezierTo(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin)
    {
        ThrowIfDisposed();
        VerifyFigure();

        Append("C");
        AppendPoint(point1);
        AppendPoint(point2);
        AppendPoint(point3);
    }

    public override void QuadraticBezierTo(Point point1, Point point2, bool isStroked, bool isSmoothJoin)
    {
        ThrowIfDisposed();
        VerifyFigure();

        Append("Q");
        AppendPoint(point1);
        AppendPoint(point2);
    }

    public override void PolyLineTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
    {
        ThrowIfDisposed();
        VerifyFigure();

        int count = points.Count;

        if (count <= 0)
        {
            return;
        }

        Append("L");

        for (int i = 0; i < count; i++)
        {
            AppendPoint(points[i]);
        }
    }

    public override void PolyBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
    {
        ThrowIfDisposed();
        VerifyFigure();

        int count = points.Count;
        count -= count % 3;

        if (count <= 0)
        {
            return;
        }

        Append("C");

        for (int i = 0; i < count; i++)
        {
            AppendPoint(points[i]);
        }
    }

    public override void PolyQuadraticBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
    {
        ThrowIfDisposed();
        VerifyFigure();

        int count = points.Count;
        count -= count % 2;

        if (count <= 0)
        {
            return;
        }

        Append("Q");

        for (int i = 0; i < count; i++)
        {
            AppendPoint(points[i]);
        }
    }

    public ReadOnlySpan<char> GetChars()
    {
        ThrowIfDisposed();

        FinishFigure();
        return _buffer.AsSpan(0, _length);
    }

    public override string ToString() => new(GetChars());

    internal override void DisposeCore()
    {
        ThrowIfDisposed();

        (char[] toReturn, _buffer) = (_buffer, null);
        ArrayPool<char>.Shared.Return(toReturn);
    }

    internal override void SetClosedState(bool closed)
    {
        _isClosed = closed;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Append(string s, bool addSeparator = true)
    {
        if (addSeparator)
        {
            EnsureCapacity(_length + 1);
            _buffer[_length++] = ' ';
        }

        EnsureCapacity(_length + s.Length);
        s.CopyTo(_buffer.AsSpan(_length));
        _length += s.Length;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Append(double d, bool addSeparator = true)
    {
        if (addSeparator)
        {
            EnsureCapacity(_length + 1);
            _buffer[_length++] = ' ';
        }

        int charsWritten;
        while (!d.TryFormat(_buffer.AsSpan(_length), out charsWritten, default, _formatProvider))
        {
            Grow();
        }
        _length += charsWritten;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AppendPoint(Point point)
    {
        Append(point.X);
        Append(point.Y);
    }

    private void EnsureCapacity(int capacity)
    {
        if (capacity <= _buffer.Length)
        {
            return;
        }

        int newCapacity = GetNewCapacity(capacity);
        char[] newBuffer = ArrayPool<char>.Shared.Rent(newCapacity);

        _buffer.AsSpan(0, _length).CopyTo(newBuffer);

        (char[] toReturn, _buffer) = (_buffer, newBuffer);

        ArrayPool<char>.Shared.Return(toReturn);
    }

    private int GetNewCapacity(int capacity)
    {
        int newCapacity = _buffer.Length * 2;

        while ((uint)newCapacity < (uint)capacity) newCapacity *= 2;

        if ((uint)newCapacity > Array.MaxLength) newCapacity = Array.MaxLength;

        if (newCapacity < capacity) newCapacity = capacity;

        return newCapacity;
    }

    private void Grow() => EnsureCapacity(_buffer.Length + 1);

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_buffer is null, this);
    }

    private void VerifyFigure()
    {
        if (!_isFigureOpened)
        {
            throw new InvalidOperationException(Strings.StreamGeometry_NeedBeginFigure);
        }
    }

    private void FinishFigure()
    {
        if (!_isFigureOpened)
        {
            return;
        }

        _isFigureOpened = false;

        if (_isClosed)
        {
            Append("Z");
        }
    }
}