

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

namespace System.Windows.Browser;

internal sealed class EventSubscriber
{
    private readonly string _scriptKey;
    private readonly string _functionName;

    public EventSubscriber(string scriptKey, string functionName)
    {
        _scriptKey = scriptKey;
        _functionName = functionName;
    }

    public void OnRaised0()
    {
        OpenSilver.Interop.ExecuteJavaScriptVoid(
            $"osjs.browserService.callScriptableObjectEvent(\"{JS.Escape(_scriptKey)}\", \"{JS.Escape(_functionName)}\", [])",
            false);
    }

    public void OnRaised1(object obj1)
    {
        OpenSilver.Interop.ExecuteJavaScriptVoid(
            $"osjs.browserService.callScriptableObjectEvent(\"{JS.Escape(_scriptKey)}\", \"{JS.Escape(_functionName)}\", [{JS.Any(obj1)}])",
            false);
    }

    public void OnRaised2(object obj1, object obj2)
    {
        OpenSilver.Interop.ExecuteJavaScriptVoid(
            $"osjs.browserService.callScriptableObjectEvent(\"{JS.Escape(_scriptKey)}\", \"{JS.Escape(_functionName)}\", [{JS.Any(obj1)}, {JS.Any(obj2)}])",
            false);
    }

    public void OnRaised3(object obj1, object obj2, object obj3)
    {
        OpenSilver.Interop.ExecuteJavaScriptVoid(
            $"osjs.browserService.callScriptableObjectEvent(\"{JS.Escape(_scriptKey)}\", \"{JS.Escape(_functionName)}\", [{JS.Any(obj1)}, {JS.Any(obj2)}, {JS.Any(obj3)}])",
            false);
    }

    public void OnRaised4(object obj1, object obj2, object obj3, object obj4)
    {
        OpenSilver.Interop.ExecuteJavaScriptVoid(
            $"osjs.browserService.callScriptableObjectEvent(\"{JS.Escape(_scriptKey)}\", \"{JS.Escape(_functionName)}\", [{JS.Any(obj1)}, {JS.Any(obj2)}, {JS.Any(obj3)}, {JS.Any(obj4)}])",
            false);
    }

    public void OnRaised5(object obj1, object obj2, object obj3, object obj4, object obj5)
    {
        OpenSilver.Interop.ExecuteJavaScriptVoid(
            $"osjs.browserService.callScriptableObjectEvent(\"{JS.Escape(_scriptKey)}\", \"{JS.Escape(_functionName)}\", [{JS.Any(obj1)}, {JS.Any(obj2)}, {JS.Any(obj3)}, {JS.Any(obj4)}, {JS.Any(obj5)}])",
            false);
    }
}
