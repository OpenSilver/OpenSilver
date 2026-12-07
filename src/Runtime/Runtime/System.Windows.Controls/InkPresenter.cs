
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
using OpenSilver.Internal;
using System.Collections.Specialized;
using System.Windows.Ink;
using System.Windows.Input;

namespace System.Windows.Controls
{
    /// <summary>
    /// Implements a rectangular surface that displays ink strokes.
    /// </summary>
    public class InkPresenter : Canvas
    {
        private HtmlElementReference _canvasDom;
        private Stroke _currentStroke;
        private StylusPoint _lastPos;
        private StylusPoint _mousePos;

        static InkPresenter()
        {
            AllowScrollOnTouchMoveProperty.OverrideMetadata(typeof(InkPresenter), new PropertyMetadata(BooleanBoxes.FalseBox));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="InkPresenter"/> class.
        /// </summary>
        public InkPresenter()
        {
            SizeChanged += new SizeChangedEventHandler(OnSizeChanged);
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e) => DrawAllStrokes();

        private void ResetCanvas(Size renderSize)
        {
            if (!_canvasDom.IsConnected) return;

            // 1 - get current size of the canvas
            // 2 - increase the actual size of our canvas
            // 3 - ensure all drawing operations are scaled
            // 4 - scale everything down using CSS
            double width = Math.Ceiling(renderSize.Width);
            double height = Math.Ceiling(renderSize.Height);
            OpenSilver.Interop.ExecuteJavaScriptVoidAsync(
                $$"""
                (function() {
                  const cvs = document.getElementById('{{_canvasDom.Uid}}');
                  const zoom = window.devicePixelRatio;
                  cvs.width = {{width}} * zoom;
                  cvs.height = {{height}} * zoom;
                  const ctx = cvs.getContext('2d');
                  ctx.imageSmoothingEnabled = true;
                  ctx.webkitImageSmoothingEnabled = true;
                  ctx.mozImageSmoothingEnabled = true;
                  ctx.msImageSmoothingEnabled = true;
                  ctx.scale(zoom, zoom);
                  ctx.lineCap = 'round';
                  ctx.lineJoin = 'round';
                })()
                """);
        }

        /// <inheritdoc />
        protected internal override HtmlElementReference CreateDomElement(HtmlElementReference parent)
        {
            (var outerDiv, _canvasDom) = INTERNAL_HtmlDomManager.CreateInkPresenterDomElementAndAppendIt(parent, this);
            return outerDiv;
        }

        /// <summary>
        /// Gets or sets the strokes that the <see cref="InkPresenter"/> displays.
        /// </summary>
        /// <returns>
        /// The collection of ink strokes that are displayed by the <see cref="InkPresenter"/>.
        /// </returns>
        public StrokeCollection Strokes
        {
            get => (StrokeCollection)GetValue(StrokesProperty);
            set => SetValueInternal(StrokesProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="Strokes"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty StrokesProperty =
            DependencyProperty.Register(
                nameof(Strokes),
                typeof(StrokeCollection),
                typeof(InkPresenter),
                new PropertyMetadata(
                    new PFCDefaultValueFactory<Stroke>(
                        static () => new StrokeCollection(),
                        static (d, dp) =>
                        {
                            InkPresenter ink = (InkPresenter)d;
                            var collection = new StrokeCollection();
                            collection.CollectionChanged += ink.OnStrokeCollectionChanged;
                            return collection;
                        }),
                    OnStrokesChanged,
                    CoerceStrokes));

        private static void OnStrokesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((InkPresenter)d).HandleStrokesPropertyChanged(e);
        }

        private static object CoerceStrokes(DependencyObject d, object baseValue)
        {
            return baseValue ?? new StrokeCollection();
        }

        private void HandleStrokesPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            var oldCollection = e.OldValue as StrokeCollection;
            if (oldCollection != null)
            {
                oldCollection.CollectionChanged -= OnStrokeCollectionChanged;
            }

            var newCollection = e.NewValue as StrokeCollection;
            if (newCollection != null)
            {
                newCollection.CollectionChanged += OnStrokeCollectionChanged;
            }

            DrawAllStrokes();
        }

        private void DrawAllStrokes()
        {
            ResetCanvas(RenderSize);

            foreach (var stroke in Strokes.InternalItems)
            {
                DrawStroke(stroke);
            }
        }

        private void DrawStroke(Stroke stroke)
        {
            var points = stroke.StylusPoints;
            if (points.InternalCount < 1)
            {
                return;
            }

            StylusPoint firstPoint = points[0];
            DrawingAttributes drawingAttributes = stroke.DrawingAttributes;

            using var scope = OpenSilver.Interop.CreateAsyncJSScope();

            if (points.InternalCount == 1)
            {
                scope.Writer.Write(
                    $$"""
                     (function() {
                       const cvs = document.getElementById('{{_canvasDom.Uid}}');
                       if (!cvs) return;
                       const ctx = cvs.getContext('2d');
                       ctx.beginPath();
                       ctx.fillStyle = '{{CSS.HexColor(drawingAttributes.Color)}}';
                       ctx.arc({{firstPoint.X}}, {{firstPoint.Y}}, {{drawingAttributes.Width}} / 2, 0, 2 * Math.PI);
                       ctx.fill();
                     })()
                     """);
            }
            else
            {
                scope.Writer.Write(
                    $$"""
                    (function() {
                      const cvs = document.getElementById('{{_canvasDom.Uid}}');
                      if (!cvs) return;
                      const ctx = cvs.getContext('2d');
                      ctx.strokeStyle = '{{CSS.HexColor(drawingAttributes.Color)}}';
                      ctx.lineWidth = '{{drawingAttributes.Width}}';
                      ctx.beginPath();
                      ctx.moveTo({{firstPoint.X}}, {{firstPoint.Y}});
                    """);

                for (int i = 1; i < points.InternalCount; i++)
                {
                    scope.Writer.Write($"  ctx.lineTo({points[i].X}, {points[i].Y});");
                }

                scope.Writer.Write("ctx.stroke(); })()");
            }
        }


        private void OnStrokeCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    if (_currentStroke != null)
                    {
                        _currentStroke.StylusPoints.CollectionChanged -= OnStylusPointsCollectionChanged;
                    }

                    _currentStroke = e.NewItems[0] as Stroke;

                    DrawStroke(_currentStroke);

                    if (_currentStroke.StylusPoints.InternalCount > 0)
                    {
                        _lastPos = _currentStroke.StylusPoints[_currentStroke.StylusPoints.InternalCount - 1];
                    }

                    _currentStroke.StylusPoints.CollectionChanged += OnStylusPointsCollectionChanged;
                    break;

                default:
                    // in all other cases, redraw canvas
                    if (e.OldItems != null)
                    {
                        foreach (Stroke stroke in e.OldItems)
                        {
                            stroke.StylusPoints.CollectionChanged -= OnStylusPointsCollectionChanged;
                            if (stroke == _currentStroke)
                            {
                                _currentStroke = null;
                            }
                        }
                    }

                    if (e.NewItems != null)
                    {
                        foreach (Stroke stroke in e.NewItems)
                        {
                            stroke.StylusPoints.CollectionChanged += OnStylusPointsCollectionChanged;
                        }
                    }

                    DrawAllStrokes();
                    break;
            }
        }

        private void OnStylusPointsCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    if (_currentStroke.StylusPoints.InternalCount > 1)
                    {
                        _mousePos = _currentStroke.StylusPoints[_currentStroke.StylusPoints.InternalCount - 1];
                        DrawCurrentPoint();
                    }
                    break;
                default:
                    DrawAllStrokes();
                    break;
            }

        }

        private void DrawCurrentPoint()
        {
            if (!INTERNAL_VisualTreeManager.IsElementInVisualTree(this) || _currentStroke == null || _currentStroke.StylusPoints.InternalCount <= 1)
            {
                return;
            }

            OpenSilver.Interop.ExecuteJavaScriptVoidAsync(
                $$"""
                (function() {
                  const cvs = document.getElementById('{{_canvasDom.Uid}}');
                  if (!cvs) return;
                  const ctx = cvs.getContext('2d');
                  ctx.strokeStyle = '{{CSS.HexColor(_currentStroke.DrawingAttributes.Color)}}';
                  ctx.lineWidth = '{{_currentStroke.DrawingAttributes.Width}}';
                  ctx.beginPath();
                  ctx.moveTo({{_lastPos.X}}, {{_lastPos.Y}});
                  ctx.lineTo({{_mousePos.X}}, {{_mousePos.Y}});
                  ctx.stroke();
                })()
                """);

            _lastPos = _mousePos;
        }
    }
}
