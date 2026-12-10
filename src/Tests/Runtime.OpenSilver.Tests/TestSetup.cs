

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

using DotNetForHtml5;
using DotNetForHtml5.Core;
using OpenSilver;
using System;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace Runtime.OpenSilver.Tests
{
    internal static class TestSetup
    {
        /// <summary>
        /// This method will be executed whenever the assembly is loaded,
        /// so before any number of tests being run.
        /// </summary>
        [ModuleInitializer]
        public static void AssemblyInitialize()
        {
            Features.Interop.UseNewLineSeparator = true;
            INTERNAL_Simulator.JavaScriptExecutionHandler = new NativeMethodsMock();

            // Instantiating Application because it sets itself as Application.Current
            _ = new App
            {
                RootVisual = new Grid(),
            };
        }

        public static event EventHandler<ExecuteJavascriptEventArgs> ExecuteJavascript;

        private static void OnExecuteJavascript(ExecuteJavascriptEventArgs e)
        {
            ExecuteJavascript?.Invoke(null, e);
        }

        private static object ExecuteJsMock(string param)
        {
            var e = new ExecuteJavascriptEventArgs
            {
                Javascript = param
            };

            OnExecuteJavascript(e);

            if (e.Handled)
            {
                return e.Result;
            }

            if (Regex.IsMatch(param, @"osjs\.inputManager\.focus\('([^""]*)'\)"))
            {
                return true;
            }

            if (Regex.IsMatch(param, @"osjs\.getProp\('([^""]*)', 'offsetWidth'\)"))
            {
                return 0;
            }

            if (Regex.IsMatch(param, @"osjs\.getProp\('([^""]*)', 'offsetHeight'\)"))
            {
                return 0;
            }

            if (Regex.IsMatch(param, @"osjs\.getBBox\('([^""]*)'\)"))
            {
                return JsonDocument.Parse("{\"x\":0,\"y\":0,\"width\":0,\"height\":0}").RootElement;
            }

            return new JsonElement();
        }

        public static void SleepWhile(Func<bool> condition, string description = null, int timeoutInMs = 2000)
        {
            const int interval = 100;
            int total = 0;

            while (condition())
            {
                Thread.Sleep(interval);
                total += interval;
                if (total >= timeoutInMs)
                {
                    throw new Exception($"Timed out on waiting while {$"'{description}'" ?? "condition"}." +
                        " Consider increasing timeout or evaluating other conditions" +
                        " that do not take this long to flip.");
                }
            }
        }

        private sealed class App : Application { }

        private sealed class NativeMethodsMock : INativeMethods
        {
            public void ExecuteJavaScript(string javaScriptToExecute) { }
            public object ExecuteJavaScriptWithResult(string javaScriptToExecute) => ExecuteJsMock(javaScriptToExecute);
            public object InvokeJS(string javascript, int referenceId, bool wantsResult) => ExecuteJsMock(javascript);
            public void InvokePendingJS(Span<byte> bytes) => ExecuteJsMock(Encoding.Unicode.GetString(bytes));
            public string CreateObjectURL(Span<byte> bytes, string mimeType) => null;
            public void WriteableBitmap_FillBufferInt32(int[] buffer, int nativeBufferId) { }
            public void WriteableBitmap_CreateFromBitmapSource(string data, Action<int, int, int> onSuccess, Action<string> onError) { }
            public void WriteableBitmap_RenderUIElement(string id, int width, int height, string transform, Action<int, int, int> onSuccess, Action<string> onError) { }
            public void WriteableImage_TransferBytes(string id, Span<byte> bytes, int width, int height) { }
        }
    }
}
