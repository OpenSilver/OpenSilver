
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
using System.Threading.Tasks;

namespace System.Windows.Media.Imaging
{
    public sealed partial class WriteableBitmap
    {
        private sealed class WriteableBitmapWasm : IWriteableBitmapImpl
        {
            private readonly WriteableBitmap _bitmap;
            private TaskCompletionSource _tcs;

            public WriteableBitmapWasm(WriteableBitmap bitmap)
            {
                Debug.Assert(bitmap != null);
                _bitmap = bitmap;
            }

            public string CreateResource(Span<byte> bytes) => OpenSilver.Interop.CreateObjectURL(bytes, "image/png");

            public async Task CreateFromBitmapSourceAsync(BitmapSource source)
            {
                _tcs = new TaskCompletionSource();

                string result = await source.GetDataStringAsync(source.InheritanceContext as UIElement);

                OpenSilver.Interop.JavaScriptRuntime.Flush();
                OpenSilver.Interop.NativeMethods.WriteableBitmap_CreateFromBitmapSource(
                    result,
                    (nativeBufferId, width, height) =>
                    {
                        OnImageDataLoadSuccess(nativeBufferId, width, height);
                        GC.KeepAlive(source);
                    },
                    (errorMessage) =>
                    {
                        OnImageDataLoadError(errorMessage);
                        GC.KeepAlive(source);
                    });

                await _tcs.Task;
            }

            public Task CreateFromUIElementAsync(UIElement element, Transform transform)
            {
                double width = element.RenderSize.Width;
                double height = element.RenderSize.Height;

                if (transform is not null)
                {
                    Rect transformedBounds = transform.TransformBounds(new Rect(0, 0, width, height));
                    width = transformedBounds.Width;
                    height = transformedBounds.Height;
                }

                return RenderUIElementAsync(
                    element,
                    transform,
                    (int)Math.Round(width),
                    (int)Math.Round(height),
                    OnImageDataLoadSuccess,
                    OnImageDataLoadError);
            }

            public Task RenderUIElementAsync(UIElement element, Transform transform, int width, int height)
                => RenderUIElementAsync(element, transform, width, height, OnRenderDataSuccess, OnRenderDataError);

            public Task WaitForCompletionAsync() => _tcs?.Task ?? Task.CompletedTask;

            private Task RenderUIElementAsync(
                UIElement element,
                Transform transform,
                int width,
                int height,
                Action<int, int, int> onSucess,
                Action<string> onError)
            {
                if (!element.OuterDiv.IsConnected)
                {
                    return Task.CompletedTask;
                }

                _tcs = new TaskCompletionSource();

                OpenSilver.Interop.JavaScriptRuntime.Flush();
                OpenSilver.Interop.NativeMethods.WriteableBitmap_RenderUIElement(
                    element.OuterDiv.Uid,
                    width,
                    height,
                    transform is null ? string.Empty : MatrixTransform.MatrixToHtmlString(transform.Matrix),
                    onSucess,
                    onError);

                return _tcs.Task;
            }

            private void OnImageDataLoadSuccess(int nativeBufferId, int width, int height)
            {
                int length = width * height;

                if (_bitmap._pixels.Length == length)
                {
                    Array.Clear(_bitmap._pixels, 0, length);
                }
                else
                {
                    _bitmap._pixels = new int[length];
                }

                FillBuffer(_bitmap, nativeBufferId);
                _bitmap.SetNaturalSize(width, height);

                _tcs.SetResult();

                // Important: we must complete the task before invalidating the WriteableBitmap
                _bitmap.Invalidate();
            }

            private void OnImageDataLoadError(string errorMessage) => _tcs.SetResult();

            private void OnRenderDataSuccess(int nativeBufferId, int width, int height)
            {
                FillBuffer(_bitmap, nativeBufferId);
                _tcs.SetResult();
            }

            private void OnRenderDataError(string errorMessage) => _tcs.SetResult();

            private static void FillBuffer(WriteableBitmap bitmap, int nativeBufferId)
            {
                OpenSilver.Interop.JavaScriptRuntime.Flush();
                OpenSilver.Interop.NativeMethods.WriteableBitmap_FillBufferInt32(bitmap._pixels, nativeBufferId);

                if (bitmap._isSilverlightCompatibilityMode)
                {
                    for (int i = 0; i < bitmap._pixels.Length; i++)
                    {
                        bitmap._pixels[i] = SwapBytes(bitmap._pixels[i]);
                    }
                }
            }
        }
    }
}
