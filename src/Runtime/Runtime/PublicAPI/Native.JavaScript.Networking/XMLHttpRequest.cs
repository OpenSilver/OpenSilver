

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
using CSHTML5.Types;
using OpenSilver.Internal;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CSHTML5.Native.JavaScript.Networking
{
    //todo: implement cors (see jsil doxhr)
    //todo: binary response

    internal enum HttpMethod
    {
        GET, POST, PUT, DELETE
    }

    internal enum XhrReadyState
    {
        UNSENT,             //0: Client has been created. open() not called yet.
        OPENED,             //1: open() has been called.
        HEADERS_RECEIVED,   //2: send() has been called, and headers and status are available.
        LOADING,	        //3: Downloading; responseText holds partial data.
        DONE,               //4: The operation is complete.
    }

    public class XMLHttpRequest
    {
        private const int _defaultTimeOut = 2000;

        private TaskCompletionSource<string> _tcs;
        private JSObjectRef _xmlHttpRequest;

        public Uri Uri { get; set; }
        public string Method { get; set; }
        public Dictionary<string, string> Headers { get; set; }
        public string Body { get; set; }

        public XMLHttpRequest()
        {
            this.Method = HttpMethod.GET.ToString();
            this.Headers = new Dictionary<string, string>();
        }

        public XMLHttpRequest(Uri uri)
            : this()
        {
            this.Uri = uri;
        }

        public XMLHttpRequest(string address)
            : this()
        {
            this.Uri = new Uri(address);
        }

        public string Execute()
        {
            JSObjectRef xhr = NewHttpRequest();

            Open(xhr, this.Method, this.Uri.ToString(), isAsync: false);
            foreach (var kv in this.Headers)
                SetRequestHeader(xhr, kv.Key, kv.Value);

            Send(xhr, this.Body);

            CheckStatusAndThrow(xhr);

            return GetResponse(xhr);
        }

        public Task<string> ExecuteAsync(int timeOut = _defaultTimeOut)
        {
            _tcs = new TaskCompletionSource<string>();

            _xmlHttpRequest = NewHttpRequest();

            OnLoad(_xmlHttpRequest, InternalOnLoad);
            OnProgress(_xmlHttpRequest, InternalOnProgress);
            OnError(_xmlHttpRequest, InternalOnError);
            OnAbort(_xmlHttpRequest, InternalOnAbort);
            OnTimeOut(_xmlHttpRequest, InternalOnTimeOut);

            Open(_xmlHttpRequest, this.Method, this.Uri.ToString(), isAsync: true);
            foreach (var kv in this.Headers)
                SetRequestHeader(_xmlHttpRequest, kv.Key, kv.Value);

            SetTimout(_xmlHttpRequest, timeOut);
            Send(_xmlHttpRequest, this.Body);

            return _tcs.Task;
        }

        private void InternalOnProgress(object e)
        {
            //TODO
        }

        private void InternalOnLoad(object e)
        {
            var exception = CheckStatus(_xmlHttpRequest);
            if (exception == null)
            {
                var response = GetResponse(_xmlHttpRequest);
                _tcs.SetResult(response);
            }
            else
            {
                _tcs.SetException(exception);
            }
        }

        private void InternalOnError(object e)
        {
            var exception = CheckStatus(_xmlHttpRequest);
            if (exception == null)
                exception = new NotSupportedException("This error type is not yet supported!");
            _tcs.SetException(exception);
        }

        private void InternalOnAbort(object e)
        {
            var exception = CheckStatus(_xmlHttpRequest);
            if (exception == null)
                exception = new NotSupportedException("This abort type is not yet supported!");
            _tcs.SetException(exception);
        }

        private void InternalOnTimeOut(object e)
        {
            var exception = new TimeoutException();
            _tcs.SetException(exception);
        }

        private void CheckStatusAndThrow(JSObjectRef xhr)
        {
            var exception = CheckStatus(xhr);
            if (exception != null)
                throw exception;
        }

        private Exception CheckStatus(JSObjectRef xhr)
        {
            //TODO: test and implement all cases
            var readState = GetReadyState(xhr);
            var status = GetStatus(xhr);
            if (status == 0)
            {
                return new Exception("no response from server or error");
            }
            if (status == 404)
            {
                return new Exception("there was a response from the server; it was a 404 meaning resource not found");
            }
            if (status >= 500)
            {
                return new Exception("there was a response from the server; it was a " + status + " meaning an error occured on the server");
            }
            if (status != 200)
            {
                return new Exception("there was a response from the server; it was a " + status);
            }
            switch (readState)
            {
                case XhrReadyState.UNSENT:
                    return new Exception("The request is not initialized!");
                case XhrReadyState.OPENED:
                    return new Exception("An error occured. Cross-Site Http Request might not be allowed at the target Url. If you own the domain of the Url, consider adding the header \"Access-Control-Allow-Origin\" to enable requests to be done at this Url.");
                case XhrReadyState.HEADERS_RECEIVED:
                case XhrReadyState.LOADING:
                    return new Exception("An error occured while submitting your request.");
                case XhrReadyState.DONE:
                    //OK
                    break;
            }
            return null;
        }

        private JSObjectRef NewHttpRequest() => (JSObjectRef)OpenSilver.Interop.ExecuteJavaScript("new XMLHttpRequest()");

        private void SetTimout(JSObjectRef xmlHttpRequest, int timeOut)
        {
            OpenSilver.Interop.ExecuteJavaScriptVoid($"{xmlHttpRequest}.timeout = {timeOut}");
        }

        private void SetRequestHeader(JSObjectRef xmlHttpRequest, string key, string header)
        {
            OpenSilver.Interop.ExecuteJavaScriptVoid($"{xmlHttpRequest}.setRequestHeader(\"{JS.Escape(key)}\", \"{JS.Escape(header)}\")");
        }

        private void OnLoad(JSObjectRef xmlHttpRequest, Action<object> onLoad)
        {
            OpenSilver.Interop.ExecuteJavaScriptVoid($"{xmlHttpRequest}.onload = {JavaScriptCallback.Create(onLoad)}");
        }

        private void OnProgress(JSObjectRef xmlHttpRequest, Action<object> onProgress)
        {
            OpenSilver.Interop.ExecuteJavaScriptVoid($"{xmlHttpRequest}.onprogress = {JavaScriptCallback.Create(onProgress)}");
        }

        private void OnError(JSObjectRef xmlHttpRequest, Action<object> onError)
        {
            OpenSilver.Interop.ExecuteJavaScriptVoid($"{xmlHttpRequest}.onerror = {JavaScriptCallback.Create(onError)}");
        }

        private void OnAbort(JSObjectRef xmlHttpRequest, Action<object> onAbort)
        {
            OpenSilver.Interop.ExecuteJavaScriptVoid($"{xmlHttpRequest}.onabort = {JavaScriptCallback.Create(onAbort)}");
        }

        private void OnTimeOut(JSObjectRef xmlHttpRequest, Action<object> onTimeOut)
        {
            OpenSilver.Interop.ExecuteJavaScriptVoid($"{xmlHttpRequest}.ontimeout = {JavaScriptCallback.Create(onTimeOut)}");
        }

        private void Open(JSObjectRef xmlHttpRequest, string method, string address, bool isAsync)
        {
            OpenSilver.Interop.ExecuteJavaScriptVoid($"{xmlHttpRequest}.open(\"{JS.Escape(method)}\", \"{JS.Escape(address)}\", {isAsync})");
        }

        private static void Send(JSObjectRef xmlHttpRequest, string body)
        {
            OpenSilver.Interop.ExecuteJavaScriptVoid($"{xmlHttpRequest}.send(\"{JS.Escape(body)}\")");
        }

        private static XhrReadyState GetReadyState(JSObjectRef xmlHttpRequest)
        {
            return (XhrReadyState)OpenSilver.Interop.ExecuteJavaScriptInt32($"{xmlHttpRequest}.readyState");
        }

        private static int GetStatus(JSObjectRef xmlHttpRequest)
        {
            return OpenSilver.Interop.ExecuteJavaScriptInt32($"{xmlHttpRequest}.status");
        }

        private static string GetResponse(JSObjectRef xmlHttpRequest)
        {
            return OpenSilver.Interop.ExecuteJavaScriptString($"{xmlHttpRequest}.responseText");
        }
    }
}
