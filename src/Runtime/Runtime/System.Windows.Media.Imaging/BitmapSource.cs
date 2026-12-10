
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

using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace System.Windows.Media.Imaging;

/// <summary>
/// Provides a source object for properties that use a bitmap.
/// </summary>
public abstract class BitmapSource : ImageSource
{
    private ObjectURL _objectURL;

    /// <summary>
    /// Sets the source of the <see cref="BitmapSource"/>.
    /// </summary>
    /// <param name="streamSource">
    /// The stream to set the source to.
    /// </param>
    public void SetSource(Stream streamSource)
    {
        if (streamSource is null && _objectURL is null)
        {
            return;
        }

        MemoryStream stream = null;

        if (streamSource is not null)
        {
            if (streamSource.Length > int.MaxValue)
            {
                throw new InvalidOperationException(
                    "The Stream set as the BitmapSource's Source is too big (more than int.MaxValue (2,147,483,647) bytes).");
            }

            stream = new MemoryStream();
            streamSource.CopyTo(stream);
            stream.Seek(0, SeekOrigin.Begin);
        }

        _objectURL?.Dispose();
        _objectURL = ObjectURL.Create(stream);

        RaiseChanged();
    }

    internal override ValueTask<string> GetDataStringAsync(UIElement parent)
    {
        string data = string.Empty;

        if (_objectURL is ObjectURL objectURL)
        {
            data = objectURL.GetURL();
        }

        return new(data);
    }

    private static readonly DependencyPropertyKey PixelHeightPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(PixelHeight),
            typeof(int),
            typeof(BitmapSource),
            new PropertyMetadata(0));

    /// <summary>
    /// Identifies the <see cref="PixelHeight"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty PixelHeightProperty = PixelHeightPropertyKey.DependencyProperty;

    /// <summary>
    /// Gets the height of the bitmap in pixels.
    /// </summary>
    public int PixelHeight => (int)GetValue(PixelHeightProperty);

    private static readonly DependencyPropertyKey PixelWidthPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(PixelWidth),
            typeof(int),
            typeof(BitmapSource),
            new PropertyMetadata(0));

    /// <summary>
    /// Identifies the <see cref="PixelWidth"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty PixelWidthProperty = PixelWidthPropertyKey.DependencyProperty;

    /// <summary>
    /// Gets the width of the bitmap in pixels.
    /// </summary>
    public int PixelWidth => (int)GetValue(PixelWidthProperty);

    internal void SetNaturalSize(int pixelWidth, int pixelHeight)
    {
        SetValueInternal(PixelWidthPropertyKey, pixelWidth);
        SetValueInternal(PixelHeightPropertyKey, pixelHeight);
    }

    private sealed class ObjectURL : IDisposable
    {
        private MemoryStream _stream;
        private string _url;
        private bool _disposed;

        public static ObjectURL Create(MemoryStream stream) => stream is null ? null : new ObjectURL(stream);

        private ObjectURL(MemoryStream stream)
        {
            Debug.Assert(stream is not null);
            _stream = stream;
        }

        ~ObjectURL() => Dispose(false);

        public string GetURL()
        {
            lock (this)
            {
                if (_disposed)
                {
                    return string.Empty;
                }

                if (_url is null)
                {
                    _url = OpenSilver.Interop.CreateObjectURL(_stream.GetBuffer().AsSpan(0, (int)_stream.Length), "image/png");
                    _stream = null;
                }

                return _url;
            }
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Dispose(true);
        }

        private void Dispose(bool disposing)
        {
            lock (this)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _stream = null;
                (string url, _url) = (_url, null);
                RevokeURL(url);
            }
        }

        private static void RevokeURL(string url)
        {
            if (!string.IsNullOrEmpty(url))
            {
                OpenSilver.Interop.RevokeObjectURLAsync(url);
            }
        }
    }
}
