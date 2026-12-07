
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
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using OpenSilver.Buffers;
using OpenSilver.Internal.Media;

namespace OpenSilver.Internal;

internal sealed class TextMeasurementService
{
    private readonly string _hostId;

    public TextMeasurementService(string hostElementId)
    {
        Debug.Assert(!string.IsNullOrEmpty(hostElementId));

        _hostId = hostElementId;

        Interop.ExecuteJavaScriptVoid($"osjs.attachMeasurementService('{hostElementId}')");
    }

    public Size MeasureView(string id,
                            string whiteSpace,
                            string overflowWrap,
                            double maxWidth,
                            string emptyVal)
    {
        string strTextSize;

        if (double.IsNaN(maxWidth) || double.IsInfinity(maxWidth))
        {
            strTextSize = Interop.ExecuteJavaScriptString(
                $"osjs.measureTextView('{_hostId}','{id}','{whiteSpace}','{overflowWrap}','','{emptyVal}')");
        }
        else
        {
            strTextSize = Interop.ExecuteJavaScriptString(
                $"osjs.measureTextView('{_hostId}','{id}','{whiteSpace}','{overflowWrap}','{maxWidth}px','{emptyVal}')");
        }

        int index = strTextSize.IndexOf('|');
        if (index > -1)
        {
            return new Size(
                double.Parse(strTextSize.AsSpan(0, index), CultureInfo.InvariantCulture),
                double.Parse(strTextSize.AsSpan(index + 1), CultureInfo.InvariantCulture));
        }
        return new Size(0, 0);
    }

    public Size MeasureTextBlock(TextBlock textblock)
    {
        (string whiteSpace, string overflowWrap) = UIElementHelpers.ToCssTextWrapping(textblock.TextWrapping);
        JSFormattable<double> lineHeight = FontProperties.ToCssLineHeight(textblock.LineHeight);
        string lineStackingStrategy = FontProperties.ToCssLineStackingStrategy(textblock.LineStackingStrategy);
        JSFormattable<TextBlock> maxWidth = new(textblock, WriteWidthConstraint);
        JSFormattable<TextBlock> innerHTML = new(textblock, WriteInnerHtml);

        string size = Interop.ExecuteJavaScriptString(
            $"osjs.measureTextBlock('{_hostId}','{innerHTML}','{whiteSpace}','{overflowWrap}','{lineHeight}','{lineStackingStrategy}','{maxWidth}')",
            false);

        int index = size.IndexOf('|');
        if (index > -1)
        {
            return new Size(
                double.Parse(size.AsSpan(0, index), CultureInfo.InvariantCulture),
                double.Parse(size.AsSpan(index + 1), CultureInfo.InvariantCulture));
        }
        return new Size(0, 0);

        static void WriteInnerHtml(TextBlock tb, JSBufferWriter writer)
        {
            foreach (Inline inline in tb.Inlines.InternalItems)
            {
                inline.WriteHtml(writer);
            }
        }

        static void WriteWidthConstraint(TextBlock tb, JSBufferWriter writer)
        {
            if (tb.TextWrapping is TextWrapping.Wrap or TextWrapping.WrapWithOverflow)
            {
                double width = tb.Width;
                if (!double.IsNaN(width))
                {
                    Thickness padding = tb.Padding;
                    writer.WriteJavaScriptFormattable(CSS.Px(Math.Max(0, width - padding.Left - padding.Right)));
                }
            }
        }
    }

    public double MeasureBaseline(IEnumerable<FontProperties> fonts)
    {
        bool isFirst = true;

        var builder = new JSBufferBuilder(512);
        var writer = new JSBufferWriter(ref builder);

        foreach (FontProperties font in fonts)
        {
            if (!isFirst)
            {
                writer.WriteSpanFormattable(',');
            }

            isFirst = false;

            writer.WriteSpanFormattable('\'');
            font.AppendCssFont(writer);
            writer.WriteSpanFormattable('\'');
        }

        try
        {
            return Interop.ExecuteJavaScriptDouble(
                $"osjs.measureBaseline('{_hostId}',{builder.WrittenSpan})", false);
        }
        finally
        {
            builder.Dispose();
        }
    }
}
