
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
using OpenSilver.Internal;

namespace System.Windows.Browser.Internal;

internal interface IJSObjectRef : IJavaScriptReference, IDisposable { }

internal sealed class WindowRef : IJSObjectRef
{
    private const string Window = "window";

    public WindowRef() { }

    void IJavaScriptFormattable.Write(JSBufferWriter writer) => writer.Write(Window);

    public void Dispose() { }
}

internal sealed class DocumentRef : IJSObjectRef
{
    private const string Document = "document";

    public DocumentRef() { }

    void IJavaScriptFormattable.Write(JSBufferWriter writer) => writer.Write(Document);

    public void Dispose() { }
}

internal sealed class JSObjectRef : IJSObjectRef
{
    private readonly string _jsRef;

    public JSObjectRef(string jsRef)
    {
        _jsRef = jsRef;
    }

    void IJavaScriptFormattable.Write(JSBufferWriter writer) => writer.Write($"osjs.browserService.getObject('{_jsRef}')");

    public void Dispose()
    {
        ScriptObject.UnregisterScriptObject(_jsRef);
        OpenSilver.Interop.ExecuteJavaScriptVoid($"osjs.browserService.releaseObject('{_jsRef}')");
    }
}
