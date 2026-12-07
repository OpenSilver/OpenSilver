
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

using OpenSilver.Internal.Media;
using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OpenSilver.Internal;

internal static class UIElementHelpers
{
    internal static void SetCharacterSpacing(this UIElement uie, int cSpacing)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.LetterSpacing, FontProperties.ToCssLetterSpacing(cSpacing));
    }

    internal static void SetFontFamily(this UIElement uie, FontFamily font)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.FontFamily, FontProperties.ToCssFontFamily(font));
    }

    internal static void SetFontStyle(this UIElement uie, FontStyle fontStyle)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.FontStyle, FontProperties.ToCssFontStyle(fontStyle));
    }

    internal static void SetFontWeight(this UIElement uie, FontWeight fontWeight)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.FontWeight, FontProperties.ToCssFontWeight(fontWeight));
    }

    internal static void SetForeground(this UIElement uie, Brush oldForeground, Brush newForeground)
    {
        switch ((oldForeground, newForeground))
        {
            case (GradientBrush, SolidColorBrush scb):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundImage, string.Empty);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundClip, string.Empty);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Color, CSS.HexColor(scb));
                break;

            case (_, SolidColorBrush scb):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Color, CSS.HexColor(scb));
                break;

            case (GradientBrush, LinearGradientBrush lgb):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundImage, CSS.Gradient(lgb, uie));
                break;

            case (_, LinearGradientBrush lgb):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundImage, CSS.Gradient(lgb, uie));
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Color, "transparent");
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundClip, "text");
                break;

            case (GradientBrush, RadialGradientBrush rgb):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundImage, CSS.Gradient(rgb, uie));
                break;

            case (_, RadialGradientBrush rgb):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundImage, CSS.Gradient(rgb, uie));
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Color, "transparent");
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundClip, "text");
                break;

            case (SolidColorBrush, null):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Color, string.Empty);
                break;

            case (GradientBrush, null):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundImage, string.Empty);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BackgroundClip, string.Empty);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Color, string.Empty);
                break;

            default:
                // ImageBrush and custom brushes are not supported. Keep using old brush.
                break;
        }
    }

    internal static void SetBackground(this UIElement uie, Brush brush)
    {
        switch (brush)
        {
            case SolidColorBrush scb:
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Background, CSS.HexColor(scb));
                break;

            case LinearGradientBrush lgb:
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Background, CSS.Gradient(lgb, uie));
                break;

            case RadialGradientBrush rgb:
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Background, CSS.Gradient(rgb, uie));
                break;

            case Brush:
                var task = brush.GetDataStringAsync(uie);
                if (!task.IsCompletedSuccessfully)
                {
                    return;
                }
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Background, task.Result);
                break;

            default:
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Background, string.Empty);
                break;
        }
    }

    internal static void SetLineHeight(this UIElement uie, double lineHeight)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.LineHeight, FontProperties.ToCssLineHeight(lineHeight));
    }

    internal static void SetLineStackingStrategy(this UIElement uie, LineStackingStrategy strategy)
    {
        const string LineStackingStrategyProperty = "--line-stacking-strategy";
        uie.OuterDiv.SetCssStyleProperty(LineStackingStrategyProperty, FontProperties.ToCssLineStackingStrategy(strategy));
    }

    internal static void SetPadding(this UIElement uie, Thickness padding)
    {
        Debug.Assert(uie is not null);
        SetThicknessHelper(uie, CssPropertyNames.Padding, padding);
    }

    internal static void SetMargin(this UIElement uie, Thickness margin)
    {
        Debug.Assert(uie is not null);
        SetThicknessHelper(uie, CssPropertyNames.Margin, margin);
    }

    internal static void SetTextAlignment(this UIElement uie, TextAlignment textAlignment)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.TextAlign, FontProperties.ToCssTextAlignment(textAlignment));
    }

    internal static void SetTextDecorations(this UIElement uie, TextDecorationCollection tdc)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.TextDecoration, FontProperties.ToCssTextDecoration(tdc));
    }

    internal static void SetTextTransform(this UIElement uie, CharacterCasing characterCasing)
    {
        Debug.Assert(uie is not null);
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.TextTransform, characterCasing switch
        {
            CharacterCasing.Lower => "lowercase",
            CharacterCasing.Upper => "uppercase",
            _ => string.Empty,
        });
    }

    internal static void SetTextTrimming(this UIElement uie, TextTrimming textTrimming)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.TextOverflow, textTrimming switch
        {
            TextTrimming.WordEllipsis or TextTrimming.CharacterEllipsis => "ellipsis",
            _ => string.Empty,
        });
    }

    internal static void SetTextWrapping(this UIElement uie, TextWrapping textWrapping)
    {
        (string whiteSpace, string overflowWrap) = ToCssTextWrapping(textWrapping);
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.WhiteSpace, whiteSpace);
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.OverflowWrap, overflowWrap);
    }

    internal static (string WhiteSpace, string OverflowWrap) ToCssTextWrapping(TextWrapping textWrapping) =>
        textWrapping switch
        {
            TextWrapping.Wrap => ("pre-wrap", "break-word"),
            TextWrapping.WrapWithOverflow => ("pre-wrap", "normal"),
            _ => ("pre", string.Empty),
        };

    internal static void SetFontSize(this UIElement uie, double fontSize)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.FontSize, FontProperties.ToCssPxFontSize(fontSize));
    }

    internal static void SetTextSelection(this UIElement uie, bool enabled)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.UserSelect, enabled ? "text" : "none");
    }

    internal static void SetInnerText(this UIElement uie, string text)
    {
        uie.OuterDiv.SetProperty("innerText", JS.Escape(text));
    }

    internal static void SetDirection(this UIElement uie, FlowDirection flowDirection)
    {
        uie.OuterDiv.SetAttribute("dir", flowDirection == FlowDirection.LeftToRight ? "ltr" : "rtl");
    }

    internal static void SetOpacity(this UIElement uie, double opacity)
    {
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Opacity, Math.Round(opacity, 2));
    }

    internal static void SetMaskImage(this UIElement uie, Brush mask)
    {
        switch (mask)
        {
            case SolidColorBrush scb:
                JSFormattable<Color> color = CSS.HexColor(scb);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.MaskImage, $"linear-gradient({color}, {color})");
                break;

            case LinearGradientBrush lgb:
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.MaskImage, CSS.Gradient(lgb, uie));
                break;

            case RadialGradientBrush rgb:
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.MaskImage, CSS.Gradient(rgb, uie));
                break;

            case ImageBrush ib:
                var task = ib.GetDataStringAsync(uie);
                if (!task.IsCompletedSuccessfully)
                {
                    return;
                }
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.MaskImage, task.Result);
                break;

            default:
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.MaskImage, string.Empty);
                break;
        }
    }

    internal static void SetOutline(this UIElement uie, bool enable)
    {
        // Every UIElement has a css class that sets 'outline' to 'none'. 'revert' will
        // roll back that change so that 'outline' can be set to the default computed value.
        HtmlElementReference focusTarget = uie.GetFocusTarget();
        if (focusTarget.IsConnected)
        {
            focusTarget.SetCssStyleProperty(CssPropertyNames.Outline, enable ? "revert" : "none");
        }
    }

    internal static void SetTransform(this UIElement uie, Transform transform)
    {
        if (transform is null || Transform.IsIdentityTransform(transform))
        {
            uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Transform, string.Empty);
            return;
        }

        if (transform.IsAffine)
        {
            uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Transform, CSS.Matrix(transform.Matrix));
        }
        else
        {
            uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.Transform, CSS.Matrix3D(transform.Matrix3D));
        }
    }

    internal static void SetZIndex(this UIElement uie, int value)
    {
        Debug.Assert(uie is not null);
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.ZIndex, value);
    }

    internal static void SetBorderRadius(this UIElement uie, CornerRadius radius)
    {
        Debug.Assert(uie is not null);
        SetCornerRadiusHelper(uie, CssPropertyNames.BorderRadius, radius);
    }

    internal static void SetBorderWidth(this UIElement uie, Thickness width)
    {
        Debug.Assert(uie is not null);
        SetThicknessHelper(uie, CssPropertyNames.BorderWidth, width);
    }

    internal static void SetBorderColor(this UIElement uie, Brush oldBrush, Brush newBrush)
    {
        switch (oldBrush, newBrush)
        {
            case (GradientBrush, SolidColorBrush solid):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSource, string.Empty);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSlice, string.Empty);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderColor, CSS.HexColor(solid));
                break;

            case (_, SolidColorBrush solid):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderColor, CSS.HexColor(solid));
                break;

            case (GradientBrush, LinearGradientBrush linear):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSource, CSS.Gradient(linear, uie));
                break;

            case (GradientBrush, RadialGradientBrush radial):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSource, CSS.Gradient(radial, uie));
                break;

            case (_, LinearGradientBrush linear):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderColor, string.Empty);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSource, CSS.Gradient(linear, uie));
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSlice, "1");
                break;

            case (_, RadialGradientBrush radial):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderColor, string.Empty);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSource, CSS.Gradient(radial, uie));
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSlice, "1");
                break;

            case (_, null):
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderColor, "transparent");
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSource, string.Empty);
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.BorderImageSlice, string.Empty);
                break;

            default:
                // ImageBrush and custom brushes are not supported.
                // Keep using old brush.
                break;
        }
    }

    internal static void SetClipPath(this UIElement uie, Geometry geometry)
    {
        Debug.Assert(uie is not null);

        if (geometry is null)
        {
            uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.ClipPath, string.Empty);
            return;
        }

        using var context = geometry.ToStringStreamContext(CultureInfo.InvariantCulture);

        if (geometry.GetFillRule() == FillRule.EvenOdd)
        {
            uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.ClipPath, $"path(evenodd, \"{context.GetChars()}\")");
        }
        else
        {
            // nonzero is the default CSS value, so it can be omitted
            uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.ClipPath, $"path(\"{context.GetChars()}\")");
        }
    }

    internal static void SetTouchAction(this UIElement uie, string value)
    {
        Debug.Assert(uie is not null);
        uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.TouchAction, value);
    }

    internal static void SetCaretColor(this UIElement uie, Brush brush)
    {
        Debug.Assert(uie is not null);

        switch (brush)
        {
            case SolidColorBrush scb:
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.CaretColor, CSS.HexColor(scb));
                break;

            default:
                uie.OuterDiv.SetCssStyleProperty(CssPropertyNames.CaretColor, string.Empty);
                break;
        }
    }

    internal static void InvalidateMeasureOnFontFamilyChanged(UIElement uie, FontFamily font)
    {
        var face = font.GetFontFace();
        if (face.IsLoaded)
        {
            InvalidateMeasure(uie);
        }
        else
        {
            face.RegisterForMeasure(uie);
            _ = face.LoadAsync();
        }
    }

    internal static void InvalidateMeasure(UIElement uie)
    {
        DependencyObject d = uie;
        while (d is not null)
        {
            if (d is FrameworkElement fe)
            {
                if (fe is TextBlock tb)
                {
                    tb.InvalidateCacheAndMeasure();
                }
                else
                {
                    fe.InvalidateMeasure();
                }
                return;
            }

            d = VisualTreeHelper.GetParent(d);
        }
    }

    private static void SetThicknessHelper(this UIElement uie, string propertyName, Thickness t)
    {
        switch (t.Top == t.Bottom, t.Left == t.Right)
        {
            case (true, true) when t.Top == t.Left:
                uie.OuterDiv.SetCssStyleProperty(propertyName, $"{t.Top}px");
                break;

            case (true, true):
                uie.OuterDiv.SetCssStyleProperty(propertyName, $"{t.Top}px {t.Left}px");
                break;

            case (false, true):
                uie.OuterDiv.SetCssStyleProperty(propertyName, $"{t.Top}px {t.Left}px {t.Bottom}px");
                break;

            default:
                uie.OuterDiv.SetCssStyleProperty(propertyName, $"{t.Top}px {t.Right}px {t.Bottom}px {t.Left}px");
                break;
        }
    }

    private static void SetCornerRadiusHelper(UIElement uie, string propertyName, CornerRadius cr)
    {
        switch (cr.TopLeft == cr.BottomRight, cr.BottomLeft == cr.TopRight)
        {
            case (true, true) when cr.TopLeft == cr.BottomLeft:
                uie.OuterDiv.SetCssStyleProperty(propertyName, $"{cr.TopLeft}px");
                break;

            case (true, true):
                uie.OuterDiv.SetCssStyleProperty(propertyName, $"{cr.TopLeft}px {cr.BottomLeft}px");
                break;

            case (false, true):
                uie.OuterDiv.SetCssStyleProperty(propertyName, $"{cr.TopLeft}px {cr.BottomLeft}px {cr.BottomRight}px");
                break;

            default:
                uie.OuterDiv.SetCssStyleProperty(propertyName, $"{cr.TopLeft}px {cr.TopRight}px {cr.BottomRight}px {cr.BottomLeft}px");
                break;
        }
    }
}
