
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
using OpenSilver;
using OpenSilver.Buffers;
using OpenSilver.Internal;
using OpenSilver.Internal.Media;
using OpenSilver.Internal.Media.Animation;
using System.Threading.Tasks;
using System.Windows.Shapes;
using Stop = (double Offset, System.Windows.Media.Color Color);

namespace System.Windows.Media
{
    /// <summary>
    /// Paints an area with a radial gradient. A focal point defines the beginning of
    /// the gradient, and a circle defines the end point of the gradient.
    /// </summary>
    public sealed class RadialGradientBrush : GradientBrush, ICloneOnAnimation<RadialGradientBrush>
    {
        private readonly bool _isClone;

        /// <summary>
        /// Initializes a new instance of the <see cref="RadialGradientBrush"/> class.
        /// </summary>
        public RadialGradientBrush() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="RadialGradientBrush"/> class
        /// that has the specified gradient stops.
        /// </summary>
        /// <param name="gradientStopCollection">
        /// The gradient stops to set on this brush.
        /// </param>
        public RadialGradientBrush(GradientStopCollection gradientStopCollection)
        {
            GradientStops = gradientStopCollection;
        }

        private RadialGradientBrush(RadialGradientBrush original)
            : base(original)
        {
            _isClone = true;

            Center = original.Center;
            GradientOrigin = original.GradientOrigin;
            RadiusX = original.RadiusX;
            RadiusY = original.RadiusY;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="RadialGradientBrush"/> class
        /// with the specified start and stop colors.
        /// </summary>
        /// <param name="startColor">
        /// Color value at the focus (<see cref="GradientOrigin"/>) of the radial gradient.
        /// </param>
        /// <param name="endColor">
        /// Color value at the outer edge of the radial gradient.
        /// </param>
        public RadialGradientBrush(Color startColor, Color endColor)
        {
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = startColor, Offset = 0 },
                new GradientStop { Color = endColor, Offset = 1 },
            };
        }

        /// <summary>
        /// Identifies the <see cref="Center"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CenterProperty =
            DependencyProperty.Register(
                nameof(Center),
                typeof(Point),
                typeof(RadialGradientBrush),
                new PropertyMetadata(new Point(0.5, 0.5)));

        /// <summary>
        /// Gets or sets the center of the outer circle of the radial gradient.
        /// </summary>
        /// <returns>
        /// The two-dimensional point located at the center of the radial gradient. The default
        /// value is a <see cref="Point"/> with value 0.5,0.5.
        /// </returns>
        public Point Center
        {
            get => (Point)GetValue(CenterProperty);
            set => SetValueInternal(CenterProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="GradientOrigin"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty GradientOriginProperty =
            DependencyProperty.Register(
                nameof(GradientOrigin),
                typeof(Point),
                typeof(RadialGradientBrush),
                new PropertyMetadata(new Point(0.5, 0.5)));

        /// <summary>
        /// Gets or sets the location of the focal point that defines the beginning of the
        /// gradient.
        /// </summary>
        /// <returns>
        /// The two-dimensional point located at the center of the radial gradient. The default
        /// value is a <see cref="Point"/> with value 0.5,0.5.
        /// </returns>
        public Point GradientOrigin
        {
            get => (Point)GetValue(GradientOriginProperty);
            set => SetValueInternal(GradientOriginProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="RadiusX"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty RadiusXProperty =
            DependencyProperty.Register(
                nameof(RadiusX),
                typeof(double),
                typeof(RadialGradientBrush),
                new PropertyMetadata(0.5));

        /// <summary>
        /// Gets or sets the horizontal radius of the outer circle of the radial gradient.
        /// </summary>
        /// <returns>
        /// The horizontal radius of the outermost circle of the radial gradient. The default
        /// is 0.5.
        /// </returns>
        public double RadiusX
        {
            get => (double)GetValue(RadiusXProperty);
            set => SetValueInternal(RadiusXProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="RadiusY"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty RadiusYProperty =
            DependencyProperty.Register(
                nameof(RadiusY),
                typeof(double),
                typeof(RadialGradientBrush),
                new PropertyMetadata(0.5));

        /// <summary>
        /// Gets or sets the vertical radius of the outer circle of a radial gradient.
        /// </summary>
        /// <returns>
        /// The vertical radius of the outer circle of a radial gradient. The default is
        /// 0.5.
        /// </returns>
        public double RadiusY
        {
            get => (double)GetValue(RadiusYProperty);
            set => SetValueInternal(RadiusYProperty, value);
        }

        bool ICloneOnAnimation<RadialGradientBrush>.IsClone => _isClone;

        RadialGradientBrush ICloneOnAnimation<RadialGradientBrush>.Clone() => new RadialGradientBrush(this);

        internal override ValueTask<string> GetDataStringAsync(UIElement parent) => new(CSS.Gradient(this, parent).ToString(512));

        internal override ISvgBrush GetSvgElement(Shape shape) => new SvgRadialGradient(shape, this);

        internal override void Write(JSBufferWriter writer, DependencyObject parent)
        {
            double opacity = Opacity;
            Point center = Center;
            (string unit, int multiplier) = MappingMode == BrushMappingMode.Absolute ? ("px", 1) : ("%", 100);
            string gradientType = SpreadMethod == GradientSpreadMethod.Repeat ? "repeating-radial-gradient" : "radial-gradient";
            int rx = (int)(RadiusX * multiplier);
            int ry = (int)(RadiusY * multiplier);
            int cx = (int)(center.X * multiplier);
            int cy = (int)(center.Y * multiplier);

            writer.Write($"{gradientType}({rx}{unit} {ry}{unit} at {cx}{unit} {cy}{unit}");
            foreach ((double offset, Color color) in GradientStops.GetSortedCollection())
            {
                writer.Write($", {CSS.HexColor(color, opacity)} {Math.Round(offset * 100, 2)}%");
            }
            writer.Write(")");
        }

        private sealed class SvgRadialGradient : ISvgBrush
        {
            private readonly RadialGradientBrush _radialGradient;
            private readonly HtmlElementReference _gradientRef;
            private readonly WeakEventToken _weakEventToken;

            public SvgRadialGradient(Shape shape, RadialGradientBrush rgb)
            {
                _radialGradient = rgb;
                _gradientRef = INTERNAL_HtmlDomManager.CreateSvgElementAndAppendIt(shape.DefsElement, "radialGradient");
                _weakEventToken = WeakEvent.Subscribe<SvgRadialGradient, Brush, EventArgs>(
                    this,
                    rgb,
                    static (instance, sender, args) => instance.OnTransformChanged(sender, args),
                    static (handler, source) => source.TransformChanged -= new EventHandler(handler),
                    static (handler, source) => source.TransformChanged += new EventHandler(handler));
            }

            public void Apply(Shape shape, string attribute)
            {
                DrawRadialGradient();
                shape.SetSvgAttribute(attribute, CSS.SvgUrl(_gradientRef.Uid));
            }

            public void Unapply(Shape shape, string attribute)
            {
                _weakEventToken.Dispose();
                INTERNAL_HtmlDomManager.RemoveNodeNative(_gradientRef);
                shape.RemoveSvgAttribute(attribute);
            }

            private void OnTransformChanged(object sender, EventArgs e)
            {
                Transform transform = ((Brush)sender).Transform;

                if (transform is null || Transform.IsIdentityTransform(transform))
                {
                    _gradientRef.RemoveAttribute("gradientTransform");
                }
                else
                {
                    _gradientRef.SetAttribute("gradientTransform", CSS.Matrix(transform.Matrix));
                }
            }

            private void DrawRadialGradient()
            {
                Point center = _radialGradient.Center;
                double cx = Math.Round(center.X, 2);
                double cy = Math.Round(center.Y, 2);
                // TODO: support ellipse shaped radial on SVG using a gradientTransform.
                double r = Math.Round(0.5 * Math.Max(0, _radialGradient.RadiusX + _radialGradient.RadiusY), 2);
                string units = ConvertBrushMappingModeToString(_radialGradient.MappingMode);
                string spreadMethod = ConvertSpreadMethodToString(_radialGradient.SpreadMethod);
                JSFormattable<Matrix> transform = CSS.Matrix(_radialGradient.Transform);
                double opacity = Math.Round(_radialGradient.Opacity, 2);

                using var scope = OpenSilver.Interop.CreateAsyncJSScope();

                scope.Writer.Write($"osjs.drawSvgRadialGradient('{_gradientRef.Uid}',{cx},{cy},{r},'{units}','{spreadMethod}','{transform}',{opacity}");
                foreach (Stop stop in _radialGradient.GetGradientStops())
                {
                    scope.Writer.Write($",{Math.Round(stop.Offset, 2)}, '{CSS.HexColor(stop.Color)}'");
                }
                scope.Writer.Write(")");
            }
        }
    }
}
