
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

using System.Windows;
using CSHTML5.Types;

namespace CSHTML5.Native.Html.Controls
{
    /// <summary>
    /// Html5 canvas rectangle.
    /// Full documentation is available at:
    /// http://cshtml5.com/links/how-to-use-the-html5-canvas.aspx
    /// </summary>
    /// <example>
    /// You can add a rectangle to the XAML as follows:
    /// <code lang="XAML" xml:space="preserve">
    /// <native:HtmlCanvas Width="1000" Height="500" xmlns:native="using:CSHTML5.Native.Html.Controls">
    ///     <native:RectangleElement X="200" Y="42" Width="100" Height="50" FillColor="Blue"/>
    /// </native:HtmlCanvas>
    /// </code>
    /// Or in C#:
    /// <code lang="C#">
    /// HtmlCanvas myCanvas = new HtmlCanvas() { Width = 1000, Height = 500 };
    /// RectangleElement myRectangle = new RectangleElement()
    /// {
    ///     X = 200,
    ///     Y = 42,
    ///     Width = 100,
    ///     Height = 50,
    ///     FillColor = Colors.Blue
    /// };
    /// myCanvas.Children.Add(myRectangle);
    /// </code>
    /// </example>
    public class RectangleElement : HtmlCanvasElement
    {
        /// <summary>
        /// Width of the rectangle
        /// </summary>
        public double Width;

        /// <summary>
        /// Height of the rectangle
        /// </summary>
        public double Height;

        /// <summary>
        /// Default rectangle constructor
        /// </summary>
        public RectangleElement()
            : base()
        {
            this.Width = 0;
            this.Height = 0;
        }

        /// <summary>
        /// Constructor with specified position and size
        /// </summary>
        /// <param name="X">X position</param>
        /// <param name="Y">Y position</param>
        /// <param name="Width">Width of the rectangle</param>
        /// <param name="Height">Height of the rectangle</param>
        public RectangleElement(double X, double Y, double Width, double Height)
            : base(X, Y)
        {
            this.Width = Width;
            this.Height = Height;
        }

        /// <summary>
        /// Draws the rectangle
        /// </summary>
        /// <param name="currentDrawingStyle">Draw style used for last element (can allow optimizations, null if unknown)</param>
        /// <param name="jsContext2d">Canvas 2d javascript context</param>
        /// <param name="xParent">X position of the parent element</param>
        /// <param name="yParent">Y position of the parent element</param>
        /// <returns>Draw style used for this element (can be null)</returns>
        public override ElementStyle Draw(ElementStyle currentDrawingStyle, object jsContext2d, double xParent = 0, double yParent = 0)
        {
            if (this.Visibility == Visibility.Visible)
            {
                var context2d = (JSObjectRef)jsContext2d;

                currentDrawingStyle = this.ApplyStyle(currentDrawingStyle, context2d);

                double x = X + xParent;
                double y = Y + yParent;
                double width = Width;
                double height = Height;

                OpenSilver.Interop.ExecuteJavaScriptVoidAsync(
                    $"""
                    {context2d}.fillRect({x}, {y}, {width}, {height});
                    {context2d}.strokeRect({x}, {y}, {width}, {height});
                    """);
            }

            return currentDrawingStyle;
        }

        public override bool IsPointed(double x, double y)
        {
            return x >= this.X && x < this.X + this.Width && y >= this.Y && y < this.Y + this.Height;
        }
    }
}
