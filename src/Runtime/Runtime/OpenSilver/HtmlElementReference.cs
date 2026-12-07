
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
using System;
using System.Runtime.CompilerServices;

namespace OpenSilver;

public readonly struct HtmlElementReference : IJavaScriptReference
{
    public HtmlElementReference(string uid)
    {
        ArgumentException.ThrowIfNullOrEmpty(uid);
        Uid = uid;
    }

    public readonly string Uid;

    public bool IsConnected => !string.IsNullOrEmpty(Uid);

    internal void SetAttribute(string name, string value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setAttr('{Uid}','{name}',\"{value}\")");

    internal void SetAttribute(string name, ReadOnlySpan<char> value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setAttr('{Uid}','{name}',\"{value}\")");

    internal void SetAttribute(string name, bool value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setAttr('{Uid}','{name}',{value})");

    // ISpanFormattable overloads
    internal void SetAttribute(string name, double value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setAttr('{Uid}','{name}',{value})");

    internal void SetAttribute(string name, int value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setAttr('{Uid}','{name}',{value})");

    // IJavaScriptFormattable overloads
    internal void SetAttribute<TState>(string name, JSFormattable<TState> value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setAttr('{Uid}','{name}',\"{value}\")");

    internal void RemoveAttribute(string name) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.unsetAttr('{Uid}','{name}')");

    internal void SetCssStyleProperty(string propertyName, string value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setCSS('{Uid}','{propertyName}','{value}')");

    internal void SetCssStyleProperty(string propertyName, double value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setCSS('{Uid}','{propertyName}','{value}')");

    internal void SetCssStyleProperty(string propertyName, int value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setCSS('{Uid}','{propertyName}','{value}')");

    internal void SetCssStyleProperty<TState>(string propertyName, JSFormattable<TState> value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setCSS('{Uid}','{propertyName}','{value}')");

    internal void SetCssStyleProperty(string propertyName, [InterpolatedStringHandlerArgument("", nameof(propertyName))] ref SetCssInterpolatedStringHandler handler)
    {
        handler.Close();
    }

    internal void SetProperty(string name, string value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setProp('{Uid}','{name}',\"{value}\")");

    internal void SetProperty(string name, double value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setProp('{Uid}','{name}',{value})");

    internal void SetProperty<TState>(string name, JSFormattable<TState> value) =>
        Interop.ExecuteJavaScriptVoidAsync($"osjs.setProp('{Uid}','{name}',\"{value}\")");

    void IJavaScriptFormattable.Write(JSBufferWriter writer) => writer.Write($"document.getElementById(\"{Uid}\")");

    public bool Equals(HtmlElementReference other) => Uid == other.Uid;

    public override bool Equals(object obj) => obj is HtmlElementReference other && Equals(other);

    public override int GetHashCode() => Uid?.GetHashCode() ?? 0;

    public static bool operator ==(HtmlElementReference left, HtmlElementReference right) => left.Equals(right);

    public static bool operator !=(HtmlElementReference left, HtmlElementReference right) => !left.Equals(right);

    [InterpolatedStringHandler]
    internal ref struct SetCssInterpolatedStringHandler
    {
        private Interop.AppendJSInterpolatedStringHandler _handler;

        public SetCssInterpolatedStringHandler(int literalLength, int formattedCount, HtmlElementReference htmlElement, string propertyName)
        {
            _handler = new Interop.AppendJSInterpolatedStringHandler(literalLength, formattedCount);
            Init(htmlElement.Uid, propertyName);
        }

        private readonly void Init(string uid, string propertyName)
        {
            _handler.AppendLiteral("osjs.setCSS('");
            _handler.AppendLiteral(uid);
            _handler.AppendLiteral("','");
            _handler.AppendLiteral(propertyName);
            _handler.AppendLiteral("','");
        }

        public readonly void AppendLiteral(string value) => _handler.AppendLiteral(value);
        public readonly void AppendFormatted(string value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(scoped ReadOnlySpan<char> value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted<T>(T value) => _handler.AppendFormatted(value);

        // ISpanFormattable overloads
        public readonly void AppendFormatted(float value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(double value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(sbyte value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(byte value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(short value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(ushort value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(int value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(uint value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(long value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(ulong value) => _handler.AppendFormatted(value);

        // IJavaScriptFormattable overloads
        public readonly void AppendFormatted<TState>(JSFormattable<TState> value) => _handler.AppendFormatted(value);
        public readonly void AppendFormatted(HtmlElementReference value) => _handler.AppendFormatted(value);

        public readonly void Close()
        {
            _handler.AppendLiteral("')");
            _handler.Close();
        }
    }
}
