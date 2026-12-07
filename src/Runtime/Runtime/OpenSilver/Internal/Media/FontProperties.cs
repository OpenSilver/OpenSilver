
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
using System.Web;
using System.Windows;
using System.Windows.Media;

namespace OpenSilver.Internal.Media;

internal readonly struct FontProperties
{
    public FontStyle FontStyle { get; init; }

    public FontWeight FontWeight { get; init; }

    public double FontSize { get; init; }

    public double LineHeight { get; init; }

    public FontFamily FontFamily { get; init; }

    public int CharacterSpacing { get; init; }

    internal void AppendCssFont(JSBufferWriter writer) =>
        AppendCssFont(writer, FontStyle, FontWeight, FontSize, LineHeight, FontFamily, false);

    internal static void AppendCssFontAsHtml(JSBufferWriter writer,
        FontStyle fontStyle,
        FontWeight fontWeight,
        double fontSize,
        double lineHeight,
        FontFamily fontFamily) => AppendCssFont(writer, fontStyle, fontWeight, fontSize, lineHeight, fontFamily, true);

    private static void AppendCssFont(JSBufferWriter writer,
        FontStyle fontStyle,
        FontWeight fontWeight,
        double fontSize,
        double lineHeight,
        FontFamily fontFamily,
        bool htmlEncode)
    {
        writer.Write($"{ToCssFontStyle(fontStyle)} {ToCssFontWeight(fontWeight)} {ToCssPxFontSize(fontSize)}");

        if (lineHeight != 0.0)
        {
            writer.Write($" / {ToCssLineHeight(lineHeight)}");
        }

        writer.Write($" {ToCssFontFamily(fontFamily, htmlEncode)}");
    }

    internal static string ToCssFontStyle(FontStyle fontStyle) =>
        fontStyle.ToOpenTypeStyle() switch
        {
            0 => "normal",
            1 => "oblique",
            _ => "italic",
        };

    internal static int ToCssFontWeight(FontWeight fontWeight) => fontWeight.ToOpenTypeWeight();

    internal static JSFormattable<double> ToCssPxFontSize(double fontSize) => CSS.Px(fontSize);

    internal static JSFormattable<double> ToCssLineHeight(double lineHeight) => new(lineHeight, WriteLineHeight);

    private static void WriteLineHeight(double lineHeight, JSBufferWriter writer)
    {
        if (lineHeight == 0.0)
        {
            writer.Write("normal");
        }
        else
        {
            writer.WriteJavaScriptFormattable(CSS.Px(lineHeight));
        }
    }

    internal static string ToCssLineStackingStrategy(LineStackingStrategy strategy) =>
        strategy switch
        {
            LineStackingStrategy.BlockLineHeight or LineStackingStrategy.BaselineToBaseline => "0",
            _ => "normal",
        };

    internal static string ToCssFontFamily(FontFamily family) => ToCssFontFamily(family, false);

    internal static string ToCssFontFamily(FontFamily family, bool htmlEncode)
    {
        string font = family.GetFontFace().CssFontName;
        if (htmlEncode)
        {
            font = HttpUtility.HtmlEncode(font);
        }
        return font;
    }

    internal static JSFormattable<int> ToCssLetterSpacing(int spacing) => new(spacing, WriteLetterSpacing);

    private static void WriteLetterSpacing(int spacing, JSBufferWriter writer)
    {
        if (spacing == 0)
        {
            writer.Write("normal");
        }
        else
        {
            writer.WriteJavaScriptFormattable(CSS.Em(spacing / 1000.0));
        }
    }

    internal static string ToCssTextDecoration(TextDecorationCollection textDecoration) => textDecoration?.ToHtmlString() ?? "none";

    internal static string ToCssTextAlignment(TextAlignment textAlignment) =>
        textAlignment switch
        {
            TextAlignment.Center => "center",
            TextAlignment.Right => "end",
            TextAlignment.Justify => "justify",
            _ => "start",
        };
}
