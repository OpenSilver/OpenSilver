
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

using OpenSilver;
using OpenSilver.Internal;
using OpenSilver.Internal.Commands;
using OpenSilver.Internal.Controls;
using System.Diagnostics;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls
{
    /// <summary>
    /// Represents a scrollable area that can contain other visible elements.
    /// </summary>
    [TemplatePart(Name = ElementScrollContentPresenterName, Type = typeof(ScrollContentPresenter))]
    [TemplatePart(Name = ElementHorizontalScrollBarName, Type = typeof(ScrollBar))]
    [TemplatePart(Name = ElementVerticalScrollBarName, Type = typeof(ScrollBar))]
    public class ScrollViewer : ContentControl
    {
        internal const double LineDelta = 16.0; // Default physical amount to scroll with one Up/Down/Left/Right key
        internal const double WheelDelta = 48.0; // Default physical amount to scroll with one MouseWheel.

        internal static bool IsPanning => PanHelper.IsPanning;

        private const string ElementScrollContentPresenterName = "ScrollContentPresenter";
        private const string ElementHorizontalScrollBarName = "HorizontalScrollBar";
        private const string ElementVerticalScrollBarName = "VerticalScrollBar";

        private readonly PanHelper _panHelper;

        // Property caching
        private Visibility _scrollVisibilityX;
        private Visibility _scrollVisibilityY;

        // Scroll property values - cache of what was computed by ISI
        private double _xPositionISI;
        private double _yPositionISI;
        private double _xExtent;
        private double _yExtent;
        private double _xSize;
        private double _ySize;

        // Event/infrastructure
        private EventHandler _layoutUpdatedHandler;
        private IScrollInfo _scrollInfo;

        private CommandQueue _queue;

        private bool _invalidatedMeasureFromArrange;

        static ScrollViewer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ScrollViewer), new PropertyMetadata(typeof(ScrollViewer)));
            KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(ScrollViewer), new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));

            EventManager.RegisterClassHandler<ScrollViewer>(RequestBringIntoViewEvent, new RequestBringIntoViewEventHandler(OnRequestBringIntoView));
            EventManager.RegisterClassHandler<ScrollViewer>(MouseLeftButtonDownEvent, new MouseButtonEventHandler(OnTouchStartThunk), true);
            EventManager.RegisterClassHandler<ScrollViewer>(PreviewMouseLeftButtonUpEvent, new MouseButtonEventHandler(OnTouchEndThunk), true);
            EventManager.RegisterClassHandler<ScrollViewer>(Mouse.MouseMoveEvent, new MouseEventHandler(OnTouchMoveThunk), true);

            var executeScrollCommandEventHandler = new ExecutedRoutedEventHandler(OnScrollCommand);
            var canExecuteScrollCommandEventHandler = new CanExecuteRoutedEventHandler(OnQueryScrollCommand);

            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.LineLeftCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.LineRightCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.PageLeftCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.PageRightCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.LineUpCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.LineDownCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.PageUpCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.PageDownCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.ScrollToLeftEndCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.ScrollToRightEndCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.ScrollToEndCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.ScrollToHomeCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.ScrollToTopCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.ScrollToBottomCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.ScrollToHorizontalOffsetCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.ScrollToVerticalOffsetCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.DeferScrollToHorizontalOffsetCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ScrollBar.DeferScrollToVerticalOffsetCommand, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);

            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ComponentCommands.ScrollPageUp, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
            CommandHelpers.RegisterCommandHandler(typeof(ScrollViewer), ComponentCommands.ScrollPageDown, executeScrollCommandEventHandler, canExecuteScrollCommandEventHandler);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ScrollViewer"/> class.
        /// </summary>
        public ScrollViewer()
        {
            _panHelper = new PanHelper(this);
        }

        /// <summary> 
        /// Reference to the ScrollContentPresenter child.
        /// </summary>
        internal ScrollContentPresenter ElementScrollContentPresenter { get; private set; }

        /// <summary> 
        /// Reference to the horizontal ScrollBar child. 
        /// </summary>
        internal ScrollBar ElementHorizontalScrollBar { get; private set; }

        /// <summary> 
        /// Reference to the vertical ScrollBar child.
        /// </summary>
        internal ScrollBar ElementVerticalScrollBar { get; private set; }

        /// <summary>
        /// Gets or sets the element that implements the <see cref="IScrollInfo"/> interface and provides 
        /// values for scrolling properties of this <see cref="ScrollViewer"/>.
        /// </summary>
        /// <returns>
        /// The element that controls scrolling properties, such as extent, offset, or viewport size.
        /// This property has no default value.
        /// </returns>
        protected internal IScrollInfo ScrollInfo
        {
            get { return _scrollInfo; }
            set
            {
                _scrollInfo = value;
                if (_scrollInfo is not null)
                {
                    _scrollInfo.CanHorizontallyScroll = HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled;
                    _scrollInfo.CanVerticallyScroll = VerticalScrollBarVisibility != ScrollBarVisibility.Disabled;
                }
            }
        }

        /// <summary>
        /// Identifies the <see cref="CanContentScroll"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CanContentScrollProperty =
            DependencyProperty.RegisterAttached(
                nameof(CanContentScroll),
                typeof(bool),
                typeof(ScrollViewer),
                new PropertyMetadata(BooleanBoxes.TrueBox));

        /// <summary>
        /// Gets or sets a value that indicates whether elements that support the 
        /// <see cref="IScrollInfo"/> interface are allowed to scroll.
        /// </summary>
        /// <returns>
        /// true if the <see cref="ScrollViewer"/> scrolls in terms of logical units; 
        /// false if the <see cref="ScrollViewer"/> scrolls in terms of physical units.
        /// The default is true.
        /// </returns>
        public bool CanContentScroll
        {
            get => (bool)GetValue(CanContentScrollProperty);
            set => SetValueInternal(CanContentScrollProperty, value);
        }

        /// <summary>
        /// Gets the value of the <see cref="CanContentScroll"/> dependency property 
        /// from a given element.
        /// </summary>
        /// <param name="element">
        /// The element from which the property value is read.
        /// </param>
        /// <returns>
        /// true if this element can scroll; otherwise, false.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="element"/> is null.
        /// </exception>
        public static bool GetCanContentScroll(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (bool)element.GetValue(CanContentScrollProperty);
        }

        /// <summary>
        /// Sets the value of the <see cref="CanContentScroll"/> dependency property 
        /// to a given element.
        /// </summary>
        /// <param name="element">
        /// The element on which to set the property value.
        /// </param>
        /// <param name="canContentScroll">
        /// The property value to set.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="element"/> is null.
        /// </exception>
        public static void SetCanContentScroll(DependencyObject element, bool canContentScroll)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValueInternal(CanContentScrollProperty, canContentScroll);
        }

        /// <summary>
        /// Gets a value that contains the horizontal offset of the scrolled content.
        /// </summary>
        /// <returns>
        /// The horizontal offset of the scrolled content. The default value is 0.0.
        /// </returns>
        public double HorizontalOffset
        {
            get => _xPositionISI;
            private set => SetValueInternal(HorizontalOffsetPropertyKey, value);
        }

        private static readonly DependencyPropertyKey HorizontalOffsetPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(HorizontalOffset),
                typeof(double),
                typeof(ScrollViewer),
                new PropertyMetadata(0.0));

        /// <summary>
        /// Identifies the <see cref="HorizontalOffset"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty HorizontalOffsetProperty = HorizontalOffsetPropertyKey.DependencyProperty;

        private static readonly DependencyPropertyKey ContentVerticalOffsetPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ContentVerticalOffset),
                typeof(double),
                typeof(ScrollViewer),
                new FrameworkPropertyMetadata(0d));

        /// <summary>
        /// Identifies the <see cref="ContentVerticalOffset"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ContentVerticalOffsetProperty = ContentVerticalOffsetPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets the vertical offset of the visible content.
        /// </summary>
        /// <returns>
        /// The vertical offset of the visible content.
        /// </returns>
        public double ContentVerticalOffset
        {
            get => (double)GetValue(ContentVerticalOffsetProperty);
            private set => SetValueInternal(ContentVerticalOffsetPropertyKey, value);
        }

        private static readonly DependencyPropertyKey ContentHorizontalOffsetPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ContentHorizontalOffset),
                typeof(double),
                typeof(ScrollViewer),
                new FrameworkPropertyMetadata(0d));

        /// <summary>
        /// Identifies the <see cref="ContentHorizontalOffset"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ContentHorizontalOffsetProperty = ContentHorizontalOffsetPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets the horizontal offset of the visible content.
        /// </summary>
        /// <returns>
        /// The horizontal offset of the visible content.
        /// </returns>
        public double ContentHorizontalOffset
        {
            get => (double)GetValue(ContentHorizontalOffsetProperty);
            private set => SetValueInternal(ContentHorizontalOffsetPropertyKey, value);
        }

        /// <summary>
        /// Gets or sets a value that indicates whether a horizontal <see cref="ScrollBar"/> 
        /// should be displayed.
        /// </summary>
        /// <returns>
        /// A <see cref="ScrollBarVisibility"/> value that indicates whether a
        /// horizontal <see cref="ScrollBar"/> should be displayed. The default 
        /// value is <see cref="ScrollBarVisibility.Hidden"/>.
        /// </returns>
        public ScrollBarVisibility HorizontalScrollBarVisibility
        {
            get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty);
            set => SetValueInternal(HorizontalScrollBarVisibilityProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="HorizontalScrollBarVisibility"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty =
            DependencyProperty.RegisterAttached(
                nameof(HorizontalScrollBarVisibility),
                typeof(ScrollBarVisibility),
                typeof(ScrollViewer),
                new PropertyMetadata(ScrollBarVisibility.Disabled, OnScrollBarVisibilityChanged));

        private static void OnScrollBarVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScrollViewer scrollViewer)
            {
                scrollViewer.InvalidateMeasure();
                if (scrollViewer.ScrollInfo is not null)
                {
                    scrollViewer.ScrollInfo.CanHorizontallyScroll = scrollViewer.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled;
                    scrollViewer.ScrollInfo.CanVerticallyScroll = scrollViewer.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled;

                    // The platform scrollbars depend on the visibilities (the ScrollContentPresenter is updated when measured).
                    (scrollViewer.ScrollInfo as VirtualizingStackPanel)?.UpdateNativeScrolling();
                }
            }
        }

        /// <summary>
        /// Gets a value that contains the vertical offset of the scrolled content.
        /// </summary>
        /// <returns>
        /// The vertical offset of the scrolled content. The default value is 0.0.
        /// </returns>
        public double VerticalOffset
        {
            get => _yPositionISI;
            private set => SetValueInternal(VerticalOffsetPropertyKey, value);
        }

        private static readonly DependencyPropertyKey VerticalOffsetPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(VerticalOffset),
                typeof(double),
                typeof(ScrollViewer),
                new PropertyMetadata(0.0));

        /// <summary>
        /// Identifies the <see cref="VerticalOffset"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty VerticalOffsetProperty = VerticalOffsetPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets or sets a value that indicates whether a vertical <see cref="ScrollBar"/> 
        /// should be displayed.
        /// </summary>
        /// <returns>
        /// A <see cref="ScrollBarVisibility"/> value that indicates whether a 
        /// vertical <see cref="ScrollBar"/> should be displayed. The default 
        /// value is <see cref="ScrollBarVisibility.Visible"/>.
        /// </returns>
        public ScrollBarVisibility VerticalScrollBarVisibility
        {
            get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty);
            set => SetValueInternal(VerticalScrollBarVisibilityProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="VerticalScrollBarVisibility"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty VerticalScrollBarVisibilityProperty =
            DependencyProperty.RegisterAttached(
                nameof(VerticalScrollBarVisibility),
                typeof(ScrollBarVisibility),
                typeof(ScrollViewer),
                new PropertyMetadata(ScrollBarVisibility.Visible, OnScrollBarVisibilityChanged));

        /// <summary>
        /// Scrolls the content that is within the <see cref="ScrollViewer"/> to the 
        /// specified horizontal offset position.
        /// </summary>
        /// <param name="offset">
        /// The position that the content scrolls to.
        /// </param>
        public void ScrollToHorizontalOffset(double offset)
        {
            double validatedOffset = ScrollContentPresenter.ValidateInputOffset(offset, nameof(offset));

            // Queue up the scroll command, which tells the content to scroll.
            // Will lead to an update of all offsets (both live and deferred).
            EnqueueCommand(Commands.SetHorizontalOffset, validatedOffset, null);
        }

        /// <summary>
        /// Scrolls the content that is within the <see cref="ScrollViewer"/> to the 
        /// specified vertical offset position.
        /// </summary>
        /// <param name="offset">
        /// The position that the content scrolls to.
        /// </param>
        public void ScrollToVerticalOffset(double offset)
        {
            double validatedOffset = ScrollContentPresenter.ValidateInputOffset(offset, nameof(offset));

            // Queue up the scroll command, which tells the content to scroll.
            // Will lead to an update of all offsets (both live and deferred).
            EnqueueCommand(Commands.SetVerticalOffset, validatedOffset, null);
        }

        private void DeferScrollToHorizontalOffset(double offset)
        {
            double validatedOffset = ScrollContentPresenter.ValidateInputOffset(offset, nameof(offset));

            // Update the offset property but not the deferred (content offset)
            // property, which will be updated when the drag operation is complete.
            HorizontalOffset = validatedOffset;
        }

        private void DeferScrollToVerticalOffset(double offset)
        {
            double validatedOffset = ScrollContentPresenter.ValidateInputOffset(offset, nameof(offset));

            // Update the offset property but not the deferred (content offset)
            // property, which will be updated when the drag operation is complete.
            VerticalOffset = validatedOffset;
        }

        /// <summary>
        /// Gets the value of the <see cref="HorizontalScrollBarVisibility"/> dependency property 
        /// from a specified element.
        /// </summary>
        /// <returns>
        /// The value of the <see cref="HorizontalScrollBarVisibility"/> dependency property.
        /// </returns>
        /// <param name="element">
        /// The element from which the property value is read.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="element"/> is null.
        /// </exception>
        public static ScrollBarVisibility GetHorizontalScrollBarVisibility(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (ScrollBarVisibility)element.GetValue(HorizontalScrollBarVisibilityProperty);
        }

        /// <summary>
        /// Sets the value of the <see cref="HorizontalScrollBarVisibility"/> dependency property 
        /// to a specified element.
        /// </summary>
        /// <param name="element">
        /// The element on which to set the property value.
        /// </param>
        /// <param name="horizontalScrollBarVisibility">
        /// The property value to set.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="element"/> is null.
        /// </exception>
        public static void SetHorizontalScrollBarVisibility(DependencyObject element, ScrollBarVisibility horizontalScrollBarVisibility)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValueInternal(HorizontalScrollBarVisibilityProperty, horizontalScrollBarVisibility);
        }

        /// <summary>
        /// Gets the value of the <see cref="VerticalScrollBarVisibility"/> dependency property 
        /// from a specified element.
        /// </summary>
        /// <returns>
        /// The value of the <see cref="VerticalScrollBarVisibility"/> dependency property.
        /// </returns>
        /// <param name="element">
        /// The element from which the property value is read.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="element"/> is null.
        /// </exception>
        public static ScrollBarVisibility GetVerticalScrollBarVisibility(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (ScrollBarVisibility)element.GetValue(VerticalScrollBarVisibilityProperty);
        }

        /// <summary>
        /// Sets the value of the <see cref="VerticalScrollBarVisibility"/> dependency property 
        /// to a specified element.
        /// </summary>
        /// <param name="element">
        /// The element on which to set the property value.
        /// </param>
        /// <param name="verticalScrollBarVisibility">
        /// The property value to set.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="element"/> is null.
        /// </exception>
        public static void SetVerticalScrollBarVisibility(DependencyObject element, ScrollBarVisibility verticalScrollBarVisibility)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValueInternal(VerticalScrollBarVisibilityProperty, verticalScrollBarVisibility);
        }

        /// <summary>
        /// Identifies the <see cref="ScrollChanged"/> routed event.
        /// </summary>
        public static readonly RoutedEvent ScrollChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(ScrollChanged),
                RoutingStrategy.Bubble,
                typeof(ScrollChangedEventHandler),
                typeof(ScrollViewer));

        /// <summary>
        /// Occurs when changes are detected to the scroll position, extent, or viewport size.
        /// </summary>
        public event ScrollChangedEventHandler ScrollChanged
        {
            add => AddHandler(ScrollChangedEvent, value);
            remove => RemoveHandler(ScrollChangedEvent, value);
        }

        /// <summary>
        /// Called when a change in scrolling state is detected, such as a change in scroll position, extent, or viewport size.
        /// </summary>
        /// <param name="e">
        /// The <see cref="ScrollChangedEventArgs"/> that contain information about the change in the scrolling state.
        /// </param>
        protected virtual void OnScrollChanged(ScrollChangedEventArgs e) => RaiseEvent(e);

        internal override void OnPreApplyTemplate()
        {
            base.OnPreApplyTemplate();

            if (TemplatedParent is not null)
            {
                BindToTemplatedParent(IsDeferredScrollingEnabledProperty);
            }
        }

        private void BindToTemplatedParent(DependencyProperty property)
        {
            if (HasDefaultValue(property))
            {
                var binding = new Binding
                {
                    RelativeSource = RelativeSource.TemplatedParent,
                    Path = new PropertyPath(property)
                };
                SetBinding(property, binding);
            }
        }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            ElementScrollContentPresenter = GetTemplateChild(ElementScrollContentPresenterName) as ScrollContentPresenter;
            ElementHorizontalScrollBar = GetTemplateChild(ElementHorizontalScrollBarName) as ScrollBar;
            ElementVerticalScrollBar = GetTemplateChild(ElementVerticalScrollBarName) as ScrollBar;

            ElementHorizontalScrollBar?.IsStandalone = false;
            ElementVerticalScrollBar?.IsStandalone = false;
        }

        private static readonly DependencyPropertyKey ScrollableHeightPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ScrollableHeight),
                typeof(double),
                typeof(ScrollViewer),
                new PropertyMetadata(0.0));

        /// <summary>
        /// Identifies the <see cref="ScrollableHeight"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ScrollableHeightProperty = ScrollableHeightPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets a value that represents the vertical size of the area that can be scrolled;
        /// the difference between the height of the extent and the height of the viewport.
        /// </summary>
        /// <returns>
        /// The vertical size of the area that can be scrolled. This property has no default value.
        /// </returns>
        public double ScrollableHeight => Math.Max(0.0, ExtentHeight - ViewportHeight);

        private static readonly DependencyPropertyKey ScrollableWidthPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ScrollableWidth),
                typeof(double),
                typeof(ScrollViewer),
                new PropertyMetadata(0.0));

        /// <summary>
        /// Identifies the <see cref="ScrollableWidth"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ScrollableWidthProperty = ScrollableWidthPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets a value that represents the horizontal size of the area that can be scrolled;
        /// the difference between the width of the extent and the width of the viewport.
        /// </summary>
        /// <returns>
        /// The horizontal size of the area that can be scrolled. This property has no default value.
        /// </returns>
        public double ScrollableWidth => Math.Max(0.0, ExtentWidth - ViewportWidth);

        private static readonly DependencyPropertyKey ViewportHeightPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ViewportHeight),
                typeof(double),
                typeof(ScrollViewer),
                new PropertyMetadata(0.0));

        /// <summary>
        /// Identifies the <see cref="ViewportHeight"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ViewportHeightProperty = ViewportHeightPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets a value that contains the vertical size of the viewable content.
        /// </summary>
        /// <returns>
        /// The vertical size of the viewable content. This property has no default value.
        /// </returns>
        public double ViewportHeight => _ySize;

        private static readonly DependencyPropertyKey ViewportWidthPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ViewportWidth),
                typeof(double),
                typeof(ScrollViewer),
                new PropertyMetadata(0.0));

        /// <summary>
        /// Identifies the <see cref="ViewportWidth"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ViewportWidthProperty = ViewportWidthPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets a value that contains the horizontal size of the viewable content.
        /// </summary>
        /// <returns>
        /// The horizontal size of the viewable content. The default value is 0.0.
        /// </returns>
        public double ViewportWidth => _xSize;

        private static readonly DependencyPropertyKey ComputedHorizontalScrollBarVisibilityPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ComputedHorizontalScrollBarVisibility),
                typeof(Visibility),
                typeof(ScrollViewer),
                null);

        /// <summary>
        /// Identifies the <see cref="ComputedHorizontalScrollBarVisibility"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ComputedHorizontalScrollBarVisibilityProperty =
            ComputedHorizontalScrollBarVisibilityPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets a value that indicates whether the horizontal <see cref="ScrollBar"/> is visible.
        /// </summary>
        /// <returns>
        /// A <see cref="Visibility"/> that indicates whether the horizontal scroll bar is visible.
        /// The default value is <see cref="Visibility.Visible"/>.
        /// </returns>
        public Visibility ComputedHorizontalScrollBarVisibility => _scrollVisibilityX;

        private static readonly DependencyPropertyKey ComputedVerticalScrollBarVisibilityPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ComputedVerticalScrollBarVisibility),
                typeof(Visibility),
                typeof(ScrollViewer),
                null);

        /// <summary>
        /// Identifies the <see cref="ComputedVerticalScrollBarVisibility"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ComputedVerticalScrollBarVisibilityProperty =
            ComputedVerticalScrollBarVisibilityPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets a value that indicates whether the vertical <see cref="ScrollBar"/> is visible.
        /// </summary>
        /// <returns>
        /// A <see cref="Visibility"/> that indicates whether the vertical scroll bar is visible.
        /// The default value is <see cref="Visibility.Visible"/>.
        /// </returns>
        public Visibility ComputedVerticalScrollBarVisibility => _scrollVisibilityY;

        private static readonly DependencyPropertyKey ExtentHeightPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ExtentHeight),
                typeof(double),
                typeof(ScrollViewer),
                new PropertyMetadata(0.0));

        /// <summary>
        /// Identifier for the <see cref="ExtentHeight"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ExtentHeightProperty = ExtentHeightPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets the vertical size of all the content for display in the <see cref="ScrollViewer"/>.
        /// </summary>
        /// <returns>
        /// The vertical size of all the content for display in the <see cref="ScrollViewer"/>.
        /// </returns>
        public double ExtentHeight => _yExtent;

        private static readonly DependencyPropertyKey ExtentWidthPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ExtentWidth),
                typeof(double),
                typeof(ScrollViewer),
                new PropertyMetadata(0.0));

        /// <summary>
        /// Identifier for the <see cref="ExtentWidth"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ExtentWidthProperty = ExtentWidthPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets the horizontal size of all the content for display in the <see cref="ScrollViewer"/>.
        /// </summary>
        /// <returns>
        /// The horizontal size of all the content for display in the <see cref="ScrollViewer"/>.
        /// </returns>
        public double ExtentWidth => _xExtent;

        /// <summary>
        /// Identifies the <see cref="IsDeferredScrollingEnabled"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsDeferredScrollingEnabledProperty =
            DependencyProperty.RegisterAttached(
                nameof(IsDeferredScrollingEnabled),
                typeof(bool),
                typeof(ScrollViewer),
                new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        /// <summary>
        /// Returns the value of the <see cref="IsDeferredScrollingEnabled"/> property for the specified object.
        /// </summary>
        /// <param name="element">
        /// The object from which to get <see cref="IsDeferredScrollingEnabled"/>.
        /// </param>
        /// <returns>
        /// true if the content is stationary when the user drags the <see cref="Thumb"/> of a <see cref="ScrollBar"/>;
        /// otherwise, false.
        /// </returns>
        public static bool GetIsDeferredScrollingEnabled(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (bool)element.GetValue(IsDeferredScrollingEnabledProperty);
        }

        /// <summary>
        /// Sets the <see cref="IsDeferredScrollingEnabled"/> property for the specified object.
        /// </summary>
        /// <param name="element">
        /// The object on which to set the <see cref="IsDeferredScrollingEnabled"/> property.
        /// </param>
        /// <param name="value">
        /// true to have the content remain stationary when the user drags the <see cref="Thumb"/> of a 
        /// <see cref="ScrollBar"/>; otherwise, false.
        /// </param>
        public static void SetIsDeferredScrollingEnabled(DependencyObject element, bool value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValueInternal(IsDeferredScrollingEnabledProperty, value);
        }

        /// <summary>
        /// Gets or sets a value that indicates whether the content is stationary when the user drags the 
        /// <see cref="Thumb"/> of a <see cref="ScrollBar"/>.
        /// </summary>
        /// <returns>
        /// true if the content is stationary when the user drags the <see cref="Thumb"/> of a <see cref="ScrollBar"/>;
        /// otherwise, false.
        /// </returns>
        public bool IsDeferredScrollingEnabled
        {
            get => (bool)GetValue(IsDeferredScrollingEnabledProperty);
            set => SetValueInternal(IsDeferredScrollingEnabledProperty, value);
        }

        /// <summary>
        /// Called when the value of properties that describe the size and location of the scroll area change.
        /// </summary>
        public void InvalidateScrollInfo()
        {
            // anybody can call this method even if we don't have ISI...
            if (ScrollInfo is not IScrollInfo isi)
            {
                return;
            }

            // This is a public API, and is expected to be called by the
            // IScrollInfo implementation when any of the scrolling properties
            // change.  Sometimes this is done independently (not as a result
            // of laying out this ScrollViewer) and that means we should re-run
            // the logic of determining visibility of autoscrollbars, if any.
            //
            // However, invalidating measure during arrange is dangerous
            // because it could lead to layout never settling down.  This has
            // been observed with the layout rounding feature and non-standard
            // DPIs causing ScrollViewer to never settle on the visibility of
            // autoscrollbars.
            //
            // To guard against this condition, we only allow measure to be
            // invalidated from arrange once.
            //
            // We also don't invalidate measure if we are in the middle of the
            // measure pass, as the ScrollViewer will already be updating the
            // visibility of the autoscrollbars.
            if (!MeasureInProgress && (!ArrangeInProgress || !_invalidatedMeasureFromArrange))
            {
                //
                // Check if we should remove/add scrollbars.
                //
                double extent = isi.ExtentWidth;
                double viewport = isi.ViewportWidth;

                if (HorizontalScrollBarVisibility == ScrollBarVisibility.Auto &&
                    ((_scrollVisibilityX == Visibility.Collapsed && DoubleUtil.GreaterThan(extent, viewport)) ||
                     (_scrollVisibilityX == Visibility.Visible && DoubleUtil.LessThanOrClose(extent, viewport))))
                {
                    InvalidateMeasure();
                }
                else
                {
                    extent = isi.ExtentHeight;
                    viewport = isi.ViewportHeight;

                    if (VerticalScrollBarVisibility == ScrollBarVisibility.Auto &&
                        ((_scrollVisibilityY == Visibility.Collapsed && DoubleUtil.GreaterThan(extent, viewport)) ||
                         (_scrollVisibilityY == Visibility.Visible && DoubleUtil.LessThanOrClose(extent, viewport))))
                    {
                        InvalidateMeasure();
                    }
                }
            }

            // If any scrolling properties have actually changed, fire public events post-layout
            if (!DoubleUtil.AreClose(HorizontalOffset, isi.HorizontalOffset) ||
                !DoubleUtil.AreClose(VerticalOffset, isi.VerticalOffset) ||
                !DoubleUtil.AreClose(ViewportWidth, isi.ViewportWidth) ||
                !DoubleUtil.AreClose(ViewportHeight, isi.ViewportHeight) ||
                !DoubleUtil.AreClose(ExtentWidth, isi.ExtentWidth) ||
                !DoubleUtil.AreClose(ExtentHeight, isi.ExtentHeight))
            {
                EnsureLayoutUpdatedHandler();
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);

            if (!e.Handled && Focus())
            {
                e.Handled = true;
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);

            if (e.Handled || ScrollInfo is null || e.Delta == 0)
            {
                return;
            }

            if (ScrollInfo is INativeScrollInfo { IsNativeScrolling: true } nativeScrollInfo)
            {
                nativeScrollInfo.HandleNativeMouseWheel(e);
                return;
            }

            if (e.Delta < 0)
            {
                if (ScrollInfo.VerticalOffset == ScrollableHeight) return;

                ScrollInfo.MouseWheelDown();
            }
            else if (e.Delta > 0)
            {
                if (ScrollInfo.VerticalOffset == 0) return;

                ScrollInfo.MouseWheelUp();
            }

            e.Handled = true;
        }

        // The platform scrollbars replace the ScrollBars of the template. They are only used when they overlay
        // the content, as they would otherwise reduce the viewport computed by the layout, and they cannot be
        // hidden along a single axis.
        internal bool AllowsNativeScrollBars =>
            OpenSilver.NativeScrolling.GetUseNativeScrollBars(this) &&
            CanUseNativeScrollBar(HorizontalScrollBarVisibility, ElementHorizontalScrollBar) &&
            CanUseNativeScrollBar(VerticalScrollBarVisibility, ElementVerticalScrollBar) &&
            NativeScrollManager.HasOverlayScrollBars;

        private bool UsesNativeScrollBars => AllowsNativeScrollBars && ScrollInfo is INativeScrollInfo { IsNativeScrolling: true };

        private static bool CanUseNativeScrollBar(ScrollBarVisibility visibility, ScrollBar templateScrollBar) =>
            visibility == ScrollBarVisibility.Disabled ||
            (visibility != ScrollBarVisibility.Hidden && templateScrollBar is not null);

        internal void MakeVisible(UIElement child, Rect rect) => EnqueueCommand(Commands.MakeVisible, 0, new MakeVisibleParams(child, rect));

        private static void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
        {
            var sv = (ScrollViewer)sender;

            if (e.TargetObject is UIElement child)
            {
                //the event starts from the elemetn itself, so if it is an SV.BringINtoView we would
                //get an SV trying to bring into view itself  - this does not work obviously
                //so don't handle if the request is about ourselves, the event will bubble
                if (child != sv && child.IsDescendantOf(sv))
                {
                    e.Handled = true;
                    sv.MakeVisible(child, e.TargetRect);
                }
            }
        }

        private static void OnTouchStartThunk(object sender, MouseButtonEventArgs e) => ((ScrollViewer)sender).OnTouchStart(e);

        private void OnTouchStart(MouseButtonEventArgs e) => _panHelper.HandleMouseLeftButtonDown(e);

        private static void OnTouchEndThunk(object sender, MouseButtonEventArgs e) => ((ScrollViewer)sender).OnTouchEnd(e);

        private void OnTouchEnd(MouseButtonEventArgs e) => _panHelper.HandleMouseLeftButtonUp(e);

        private static void OnTouchMoveThunk(object sender, MouseEventArgs e) => ((ScrollViewer)sender).OnTouchMove(e);

        private void OnTouchMove(MouseEventArgs e) => _panHelper.HandleMouseMove(e);

        private static void OnScrollCommand(object target, ExecutedRoutedEventArgs args)
        {
            if (args.Command == ScrollBar.DeferScrollToHorizontalOffsetCommand)
            {
                if (args.Parameter is double hOffset)
                {
                    ((ScrollViewer)target).DeferScrollToHorizontalOffset(hOffset);
                }
            }
            else if (args.Command == ScrollBar.DeferScrollToVerticalOffsetCommand)
            {
                if (args.Parameter is double vOffset)
                {
                    ((ScrollViewer)target).DeferScrollToVerticalOffset(vOffset);
                }
            }
            else if (args.Command == ScrollBar.LineLeftCommand)
            {
                ((ScrollViewer)target).LineLeft();
            }
            else if (args.Command == ScrollBar.LineRightCommand)
            {
                ((ScrollViewer)target).LineRight();
            }
            else if (args.Command == ScrollBar.PageLeftCommand)
            {
                ((ScrollViewer)target).PageLeft();
            }
            else if (args.Command == ScrollBar.PageRightCommand)
            {
                ((ScrollViewer)target).PageRight();
            }
            else if (args.Command == ScrollBar.LineUpCommand)
            {
                ((ScrollViewer)target).LineUp();
            }
            else if (args.Command == ScrollBar.LineDownCommand)
            {
                ((ScrollViewer)target).LineDown();
            }
            else if (args.Command == ScrollBar.PageUpCommand || args.Command == ComponentCommands.ScrollPageUp)
            {
                ((ScrollViewer)target).PageUp();
            }
            else if (args.Command == ScrollBar.PageDownCommand || args.Command == ComponentCommands.ScrollPageDown)
            {
                ((ScrollViewer)target).PageDown();
            }
            else if (args.Command == ScrollBar.ScrollToEndCommand)
            {
                ((ScrollViewer)target).ScrollToEnd();
            }
            else if (args.Command == ScrollBar.ScrollToHomeCommand)
            {
                ((ScrollViewer)target).ScrollToHome();
            }
            else if (args.Command == ScrollBar.ScrollToLeftEndCommand)
            {
                ((ScrollViewer)target).ScrollToLeftEnd();
            }
            else if (args.Command == ScrollBar.ScrollToRightEndCommand)
            {
                ((ScrollViewer)target).ScrollToRightEnd();
            }
            else if (args.Command == ScrollBar.ScrollToTopCommand)
            {
                ((ScrollViewer)target).ScrollToTop();
            }
            else if (args.Command == ScrollBar.ScrollToBottomCommand)
            {
                ((ScrollViewer)target).ScrollToBottom();
            }
            else if (args.Command == ScrollBar.ScrollToHorizontalOffsetCommand)
            {
                if (args.Parameter is double hOffset)
                {
                    ((ScrollViewer)target).ScrollToHorizontalOffset(hOffset);
                }
            }
            else if (args.Command == ScrollBar.ScrollToVerticalOffsetCommand)
            {
                if (args.Parameter is double vOffset)
                {
                    ((ScrollViewer)target).ScrollToVerticalOffset(vOffset);
                }
            }
        }

        private static void OnQueryScrollCommand(object target, CanExecuteRoutedEventArgs args)
        {
            args.CanExecute = true;

            //  ScrollViewer is capable of execution of the majority of commands.
            //  The only special case is the component commands below.
            //  When scroll viewer is a primitive / part of another control
            //  capable to handle scrolling - scroll viewer leaves it up
            //  to the control to deal with component commands...
            if (args.Command == ComponentCommands.ScrollPageUp || args.Command == ComponentCommands.ScrollPageDown)
            {
                Control templatedParentControl = target is ScrollViewer scrollViewer ? scrollViewer.TemplatedParent as Control : null;

                if (templatedParentControl is not null && templatedParentControl.HandlesScrolling)
                {
                    args.CanExecute = false;
                    args.ContinueRouting = true;

                    // It is important to handle this event to prevent any
                    // other ScrollViewers in the ancestry from claiming it.
                    args.Handled = true;
                }
            }
            else if (args.Command == ScrollBar.DeferScrollToHorizontalOffsetCommand || args.Command == ScrollBar.DeferScrollToVerticalOffsetCommand)
            {
                // The scroll bar has indicated that a drag operation is in progress.
                // If deferred scrolling is disabled, then mark the command as
                // not executable so that the scroll bar will fire the regular scroll
                // command, and the scroll viewer will do live scrolling.
                if (target is ScrollViewer scrollViewer && !scrollViewer.IsDeferredScrollingEnabled)
                {
                    args.CanExecute = false;

                    // It is important to handle this event to prevent any
                    // other ScrollViewers in the ancestry from claiming it.
                    args.Handled = true;
                }
            }
        }

        private bool TemplatedParentHandlesScrolling => TemplatedParent is Control c && c.HandlesScrolling;

        /// <summary>
        /// Responds to specific keyboard input and invokes associated scrolling behavior.
        /// </summary>
        /// <param name="e">
        /// Required arguments for this event.
        /// </param>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Handled || ScrollInfo is null || TemplatedParentHandlesScrolling)
            {
                return;
            }

            // If the ScrollViewer has focus or other that arrow key is pressed
            // then it only scrolls
            if (e.OriginalSource == this)
            {
                ScrollInDirection(e);
            }
            else
            {
                // Focus is on the element within the ScrollViewer
                // If arrow key is pressed
                if (OpenSilverCompatibilityPreferences.MoveFocusWithArrowKeys &&
                    (e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Up || e.Key == Key.Down))
                {
                    var viewPort = ElementScrollContentPresenter;

                    // If style changes and ConentSite cannot be found - just scroll and exit
                    if (viewPort is null)
                    {
                        ScrollInDirection(e);
                        return;
                    }

                    FocusNavigationDirection direction = KeyboardNavigation.KeyToTraversalDirection(e.Key);
                    DependencyObject predictedFocus = null;
                    DependencyObject focusedElement = Keyboard.FocusedElement as DependencyObject;
                    bool isFocusWithinViewport = IsInViewport(viewPort, focusedElement);

                    if (isFocusWithinViewport)
                    {
                        // Navigate from current focused element
                        if (focusedElement is UIElement currentFocusUIElement)
                        {
                            predictedFocus = currentFocusUIElement.PredictFocus(direction);
                        }
                    }
                    else
                    {
                        // Navigate from current viewport
                        predictedFocus = viewPort.PredictFocus(direction);
                    }

                    if (predictedFocus == null)
                    {
                        // predictedFocus is null - just scroll
                        ScrollInDirection(e);
                    }
                    else
                    {
                        if (IsInViewport(viewPort, predictedFocus))
                        {
                            // Case 1: predictedFocus is entirely in current view port
                            // Action: Set focus to predictedFocus, handle the event and exit

                            ((IInputElement)predictedFocus).Focus();
                            e.Handled = true;
                        }
                        else
                        {
                            // Case 2: else - predictedFocus is not entirely in the viewport
                            // Scroll in the direction
                            // If predictedFocus is in the new viewport - set focus
                            // handle the event and exit

                            ScrollInDirection(e);
                            UpdateLayout();
                            if (IsInViewport(viewPort, predictedFocus))
                            {
                                ((IInputElement)predictedFocus).Focus();
                            }
                        }
                    }
                }
                else
                {
                    // If other than arrow Key is down
                    ScrollInDirection(e);
                }
            }
        }

        // Returns true only if element is partly visible in the current viewport
        private bool IsInViewport(ScrollContentPresenter scp, DependencyObject element)
        {
            var baseRoot = VisualTreeHelper.GetVisualRoot(scp);
            var elementRoot = VisualTreeHelper.GetVisualRoot(element);

            // If scp and element are not under the same root, find the
            // parent of root of element and try with it instead and so on.
            while (baseRoot != elementRoot)
            {
                if (elementRoot is null)
                {
                    return false;
                }

                if (elementRoot is not FrameworkElement fe)
                {
                    return false;
                }

                element = fe.Parent;

                if (element is null)
                {
                    return false;
                }

                elementRoot = VisualTreeHelper.GetVisualRoot(element);
            }

            Rect viewPortRect = KeyboardNavigation.GetRectangle(scp);
            Rect elementRect = KeyboardNavigation.GetRectangle(element);
            return viewPortRect.IntersectsWith(elementRect);
        }

        internal void ScrollInDirection(KeyEventArgs e)
        {
            bool fControlDown = (e.KeyboardDevice.Modifiers & ModifierKeys.Control) != 0;
            bool fAltDown = (e.KeyboardDevice.Modifiers & ModifierKeys.Alt) != 0;

            // We don't handle Alt + Key
            if (!fAltDown)
            {
                bool fInvertForRTL = FlowDirection == FlowDirection.RightToLeft;
                switch (e.Key)
                {
                    case Key.Left:
                        if (fInvertForRTL) LineRight(); else LineLeft();
                        e.Handled = true;
                        break;
                    case Key.Right:
                        if (fInvertForRTL) LineLeft(); else LineRight();
                        e.Handled = true;
                        break;
                    case Key.Up:
                        LineUp();
                        e.Handled = true;
                        break;
                    case Key.Down:
                        LineDown();
                        e.Handled = true;
                        break;
                    case Key.PageUp:
                        PageUp();
                        e.Handled = true;
                        break;
                    case Key.PageDown:
                        PageDown();
                        e.Handled = true;
                        break;
                    case Key.Home:
                        if (fControlDown) ScrollToTop(); else ScrollToLeftEnd();
                        e.Handled = true;
                        break;
                    case Key.End:
                        if (fControlDown) ScrollToBottom(); else ScrollToRightEnd();
                        e.Handled = true;
                        break;
                }
            }
        }

        internal void ScrollInDirection(Key key)
        {
            if (ScrollInfo is not null)
            {
                bool fInvertForRTL = FlowDirection == FlowDirection.RightToLeft;
                switch (key)
                {
                    case Key.Left:
                        if (fInvertForRTL) LineRight(); else LineLeft();
                        break;
                    case Key.Right:
                        if (fInvertForRTL) LineLeft(); else LineRight();
                        break;
                    case Key.Up:
                        LineUp();
                        break;
                    case Key.Down:
                        LineDown();
                        break;
                }
            }
        }

        protected override AutomationPeer OnCreateAutomationPeer()
            => new ScrollViewerAutomationPeer(this);

        /// <summary>
        /// Measures the content of a <see cref="ScrollViewer"/> element.
        /// </summary>
        /// <param name="constraint">
        /// The upper limit <see cref="Size"/> that should not be exceeded.
        /// </param>
        /// <returns>
        /// The computed desired limit <see cref="Size"/> of the <see cref="ScrollViewer"/> element.
        /// </returns>
        protected override Size MeasureOverride(Size constraint)
        {
            bool useNativeScrollBars = UsesNativeScrollBars;
            Size desiredSize = MeasureContent(constraint, useNativeScrollBars);

            // Managed scrolling captures touches only while a scrollbar is visible.
            ElementScrollContentPresenter?.UpdateNativeScrolling();

            // Whether the content is natively scrolled is only known once it has been measured (the template
            // can be applied, and the scrolling mode can change, during measure).
            if (useNativeScrollBars != UsesNativeScrollBars)
            {
                desiredSize = MeasureContent(constraint, !useNativeScrollBars);
                ElementScrollContentPresenter?.UpdateNativeScrolling();
            }

            if (!ArrangeDirty && _invalidatedMeasureFromArrange)
            {
                // If we invalidated measure from a previous arrange pass, but
                // if after the following measure pass we are not dirty for
                // arrange, then ArrangeOverride will not get called, and we
                // need to clean up our state here.
                _invalidatedMeasureFromArrange = false;
            }

            return desiredSize;
        }

        // The ScrollBars of the template are collapsed while the platform scrollbars are used.
        private Size MeasureContent(Size constraint, bool useNativeScrollBars)
        {
            IScrollInfo isi = ScrollInfo;

            UIElement child = VisualChildrenCount > 0 ? GetVisualChild(0) : null;
            ScrollBarVisibility vsbv = VerticalScrollBarVisibility;
            ScrollBarVisibility hsbv = HorizontalScrollBarVisibility;
            Size desiredSize = new Size();

            if (child != null)
            {
                bool vsbAuto = vsbv == ScrollBarVisibility.Auto && !useNativeScrollBars;
                bool hsbAuto = hsbv == ScrollBarVisibility.Auto && !useNativeScrollBars;
                bool vDisableScroll = vsbv == ScrollBarVisibility.Disabled;
                bool hDisableScroll = hsbv == ScrollBarVisibility.Disabled;
                Visibility vv = vsbv == ScrollBarVisibility.Visible && !useNativeScrollBars ? Visibility.Visible : Visibility.Collapsed;
                Visibility hv = hsbv == ScrollBarVisibility.Visible && !useNativeScrollBars ? Visibility.Visible : Visibility.Collapsed;

                if (_scrollVisibilityY != vv)
                {
                    _scrollVisibilityY = vv;
                    SetValueInternal(ComputedVerticalScrollBarVisibilityPropertyKey, _scrollVisibilityY);
                }
                if (_scrollVisibilityX != hv)
                {
                    _scrollVisibilityX = hv;
                    SetValueInternal(ComputedHorizontalScrollBarVisibilityPropertyKey, _scrollVisibilityX);
                }

                if (isi != null)
                {
                    isi.CanHorizontallyScroll = !hDisableScroll;
                    isi.CanVerticallyScroll = !vDisableScroll;
                }

                child.Measure(constraint);

                // it could now be here as a result of visual template expansion that happens during Measure
                isi = ScrollInfo;

                if (isi != null && (hsbAuto || vsbAuto))
                {
                    bool makeHorizontalBarVisible = hsbAuto && DoubleUtil.GreaterThan(isi.ExtentWidth, isi.ViewportWidth);
                    bool makeVerticalBarVisible = vsbAuto && DoubleUtil.GreaterThan(isi.ExtentHeight, isi.ViewportHeight);

                    if (makeHorizontalBarVisible)
                    {
                        if (_scrollVisibilityX != Visibility.Visible)
                        {
                            _scrollVisibilityX = Visibility.Visible;
                            SetValueInternal(ComputedHorizontalScrollBarVisibilityPropertyKey, _scrollVisibilityX);
                        }
                    }

                    if (makeVerticalBarVisible)
                    {
                        if (_scrollVisibilityY != Visibility.Visible)
                        {
                            _scrollVisibilityY = Visibility.Visible;
                            SetValueInternal(ComputedVerticalScrollBarVisibilityPropertyKey, _scrollVisibilityY);
                        }
                    }

                    if (makeHorizontalBarVisible || makeVerticalBarVisible)
                    {
                        // Remeasure our visual tree.
                        // Requires this extra invalidation because we need to remeasure Grid which is not neccessarily dirty now
                        // since we only invlaidated scrollbars but we don't have LayoutUpdate loop at our disposal here
                        child.InvalidateMeasure();
                        child.Measure(constraint);
                    }

                    //if both are Auto, then appearance of one scrollbar may causes appearance of another.
                    //If we don't re-check here, we get some part of content covered by auto scrollbar and can never reach to it since
                    //another scrollbar may not appear (in cases when viewport==extent) - bug 1199443
                    if (hsbAuto && vsbAuto && makeHorizontalBarVisible != makeVerticalBarVisible)
                    {
                        bool makeHorizontalBarVisible2 = !makeHorizontalBarVisible && DoubleUtil.GreaterThan(isi.ExtentWidth, isi.ViewportWidth);
                        bool makeVerticalBarVisible2 = !makeVerticalBarVisible && DoubleUtil.GreaterThan(isi.ExtentHeight, isi.ViewportHeight);

                        if (makeHorizontalBarVisible2)
                        {
                            if (_scrollVisibilityX != Visibility.Visible)
                            {
                                _scrollVisibilityX = Visibility.Visible;
                                SetValueInternal(ComputedHorizontalScrollBarVisibilityPropertyKey, _scrollVisibilityX);
                            }
                        }
                        else if (makeVerticalBarVisible2) //only one can be true
                        {
                            if (_scrollVisibilityY != Visibility.Visible)
                            {
                                _scrollVisibilityY = Visibility.Visible;
                                SetValueInternal(ComputedVerticalScrollBarVisibilityPropertyKey, _scrollVisibilityY);
                            }
                        }

                        if (makeHorizontalBarVisible2 || makeVerticalBarVisible2)
                        {
                            // Remeasure our visual tree.
                            // Requires this extra invalidation because we need to remeasure Grid which is not neccessarily dirty now
                            // since we only invlaidated scrollbars but we don't have LayoutUpdate loop at our disposal here
                            child.InvalidateMeasure();
                            child.Measure(constraint);
                        }
                    }
                }

                desiredSize = child.DesiredSize;
            }

            return desiredSize;
        }

        /// <summary>
        /// Arranges the content of the <see cref="ScrollViewer"/>.
        /// </summary>
        /// <param name="arrangeSize">
        /// The final area within the parent that this element should use to arrange itself and its children.
        /// </param>
        protected override Size ArrangeOverride(Size arrangeSize)
        {
            bool previouslyInvalidatedMeasureFromArrange = _invalidatedMeasureFromArrange;

            Size size = base.ArrangeOverride(arrangeSize);

            if (previouslyInvalidatedMeasureFromArrange)
            {
                // If we invalidated measure from a previous arrange pass,
                // then we are not supposed to invalidate measure this time.
                Debug.Assert(!MeasureDirty);
                _invalidatedMeasureFromArrange = false;
            }
            else
            {
                _invalidatedMeasureFromArrange = MeasureDirty;
            }

            return size;
        }

        /// <summary>
        /// Scrolls the <see cref="ScrollViewer"/> content upward by one line.
        /// </summary>
        public void LineUp() => EnqueueCommand(Commands.LineUp, 0, null);

        /// <summary>
        /// Scrolls the <see cref="ScrollViewer"/> content downward by one line.
        /// </summary>
        public void LineDown() => EnqueueCommand(Commands.LineDown, 0, null);

        /// <summary>
        /// Scrolls the <see cref="ScrollViewer"/> content to the left by a predetermined amount.
        /// </summary>
        public void LineLeft() => EnqueueCommand(Commands.LineLeft, 0, null);

        /// <summary>
        /// Scrolls the <see cref="ScrollViewer"/> content to the right by a predetermined amount.
        /// </summary>
        public void LineRight() => EnqueueCommand(Commands.LineRight, 0, null);

        /// <summary>
        /// Scrolls the <see cref="ScrollViewer"/> content upward by one page.
        /// </summary>
        public void PageUp() => EnqueueCommand(Commands.PageUp, 0, null);

        /// <summary>
        /// Scrolls the <see cref="ScrollViewer"/> content downward by one page.
        /// </summary>
        public void PageDown() => EnqueueCommand(Commands.PageDown, 0, null);

        /// <summary>
        /// Scrolls the <see cref="ScrollViewer"/> content to the left by one page.
        /// </summary>
        public void PageLeft() => EnqueueCommand(Commands.PageLeft, 0, null);

        /// <summary>
        /// Scrolls the <see cref="ScrollViewer"/> content to the right by one page.
        /// </summary>
        public void PageRight() => EnqueueCommand(Commands.PageRight, 0, null);

        /// <summary>
        /// Scrolls horizontally to the beginning of the <see cref="ScrollViewer"/> content.
        /// </summary>
        public void ScrollToLeftEnd() => EnqueueCommand(Commands.SetHorizontalOffset, double.NegativeInfinity, null);

        /// <summary>
        /// Scrolls horizontally to the end of the <see cref="ScrollViewer"/> content.
        /// </summary>
        public void ScrollToRightEnd() => EnqueueCommand(Commands.SetHorizontalOffset, double.PositiveInfinity, null);

        /// <summary>
        /// Scrolls to the beginning of the <see cref="ScrollViewer"/> content.
        /// </summary>
        public void ScrollToHome()
        {
            EnqueueCommand(Commands.SetHorizontalOffset, double.NegativeInfinity, null);
            EnqueueCommand(Commands.SetVerticalOffset, double.NegativeInfinity, null);
        }

        /// <summary>
        /// Scrolls to the end of the <see cref="ScrollViewer"/> content.
        /// </summary>
        public void ScrollToEnd()
        {
            EnqueueCommand(Commands.SetHorizontalOffset, double.NegativeInfinity, null);
            EnqueueCommand(Commands.SetVerticalOffset, double.PositiveInfinity, null);
        }

        /// <summary>
        /// Scrolls vertically to the beginning of the <see cref="ScrollViewer"/> content.
        /// </summary>
        public void ScrollToTop() => EnqueueCommand(Commands.SetVerticalOffset, double.NegativeInfinity, null);

        /// <summary>
        /// Scrolls vertically to the end of the <see cref="ScrollViewer"/> content.
        /// </summary>
        public void ScrollToBottom() => EnqueueCommand(Commands.SetVerticalOffset, double.PositiveInfinity, null);

        //returns true if there was a command sent to ISI
        private bool ExecuteNextCommand()
        {
            IScrollInfo isi = ScrollInfo;
            if (isi is null) return false;

            Command cmd = _queue.Fetch();
            switch (cmd.Code)
            {
                case Commands.LineUp: isi.LineUp(); break;
                case Commands.LineDown: isi.LineDown(); break;
                case Commands.LineLeft: isi.LineLeft(); break;
                case Commands.LineRight: isi.LineRight(); break;

                case Commands.PageUp: isi.PageUp(); break;
                case Commands.PageDown: isi.PageDown(); break;
                case Commands.PageLeft: isi.PageLeft(); break;
                case Commands.PageRight: isi.PageRight(); break;

                case Commands.SetHorizontalOffset: isi.SetHorizontalOffset(cmd.Param); break;
                case Commands.SetVerticalOffset: isi.SetVerticalOffset(cmd.Param); break;

                case Commands.MakeVisible:
                    {
                        if (cmd.MakeVisibleParam.Child is UIElement child
                            && isi is UIElement visi
                            && (visi == child || visi.IsAncestorOf(child))
                            //  bug 1616807. ISI could be removed from visual tree,
                            //  but ScrollViewer.ScrollInfo may not reflect this yet.
                            && IsAncestorOf(visi))
                        {
                            Rect targetRect = cmd.MakeVisibleParam.TargetRect;
                            if (targetRect.IsEmpty)
                            {
                                targetRect = new Rect(child.RenderSize);
                            }

                            // (ScrollContentPresenter.MakeVisible can cause an exception when encountering an empty rectangle)
                            // Workaround:
                            // The method throws InvalidOperationException in some scenarios where it should return Rect.Empty.
                            // Do not workaround for derived classes.
                            Rect rcNew;
                            if (isi.GetType() == typeof(ScrollContentPresenter))
                            {
                                rcNew = ((ScrollContentPresenter)isi).MakeVisible(child, targetRect, false);
                            }
                            else
                            {
                                rcNew = isi.MakeVisible(child, targetRect);
                            }

                            if (!rcNew.IsEmpty)
                            {
                                // clip the new rect to isi's bounds, in case isi didn't.
                                // The ancestor's scroll should only depend on the visible
                                // portion of the new rect.
                                rcNew.Intersect(new Rect(visi.RenderSize));

                                var t = visi.InternalTransformToAncestor(this);
                                rcNew = Matrix3DUtil.TransformBounds(t, rcNew);
                            }

                            BringIntoView(rcNew);
                        }
                    }
                    break;

                case Commands.Invalid: return false;
            }
            return true;
        }

        private void EnqueueCommand(Commands code, double param, MakeVisibleParams mvp)
        {
            _queue.Enqueue(new Command(code, param, mvp));
            EnsureQueueProcessing();
        }

        private void EnsureQueueProcessing()
        {
            if (!_queue.IsEmpty())
            {
                EnsureLayoutUpdatedHandler();
            }
        }

        // LayoutUpdated event handler.
        // 1. executes next queued command, if any
        // 2. If no commands to execute, updates properties and fires events
        private void OnLayoutUpdated(object sender, EventArgs e)
        {
            // if there was a command, execute it and leave the handler for the next pass
            if (ExecuteNextCommand())
            {
                InvalidateArrange();
                return;
            }

            if (ScrollInfo is IScrollInfo isi)
            {
                double oldActualHorizontalOffset = HorizontalOffset;
                double oldActualVerticalOffset = VerticalOffset;

                double oldViewportWidth = ViewportWidth;
                double oldViewportHeight = ViewportHeight;

                double oldExtentWidth = ExtentWidth;
                double oldExtentHeight = ExtentHeight;

                double oldScrollableWidth = ScrollableWidth;
                double oldScrollableHeight = ScrollableHeight;

                bool changed = false;

                //
                // Go through scrolling properties updating values.
                //
                if (!DoubleUtil.AreClose(oldActualHorizontalOffset, isi.HorizontalOffset))
                {
                    _xPositionISI = isi.HorizontalOffset;
                    HorizontalOffset = _xPositionISI;
                    ContentHorizontalOffset = _xPositionISI;
                    changed = true;
                }

                if (!DoubleUtil.AreClose(oldActualVerticalOffset, isi.VerticalOffset))
                {
                    _yPositionISI = isi.VerticalOffset;
                    VerticalOffset = _yPositionISI;
                    ContentVerticalOffset = _yPositionISI;
                    changed = true;
                }

                if (!DoubleUtil.AreClose(oldViewportWidth, isi.ViewportWidth))
                {
                    _xSize = isi.ViewportWidth;
                    SetValueInternal(ViewportWidthPropertyKey, _xSize);
                    changed = true;
                }

                if (!DoubleUtil.AreClose(oldViewportHeight, isi.ViewportHeight))
                {
                    _ySize = isi.ViewportHeight;
                    SetValueInternal(ViewportHeightPropertyKey, _ySize);
                    changed = true;
                }

                if (!DoubleUtil.AreClose(oldExtentWidth, isi.ExtentWidth))
                {
                    _xExtent = isi.ExtentWidth;
                    SetValueInternal(ExtentWidthPropertyKey, _xExtent);
                    changed = true;
                }

                if (!DoubleUtil.AreClose(oldExtentHeight, isi.ExtentHeight))
                {
                    _yExtent = isi.ExtentHeight;
                    SetValueInternal(ExtentHeightPropertyKey, _yExtent);
                    changed = true;
                }

                // ScrollableWidth/Height are dependant on Viewport and Extent set above.  This check must be done after those.
                double scrollableWidth = ScrollableWidth;
                if (!DoubleUtil.AreClose(oldScrollableWidth, ScrollableWidth))
                {
                    SetValueInternal(ScrollableWidthPropertyKey, scrollableWidth);
                    changed = true;
                }

                double scrollableHeight = ScrollableHeight;
                if (!DoubleUtil.AreClose(oldScrollableHeight, ScrollableHeight))
                {
                    SetValueInternal(ScrollableHeightPropertyKey, scrollableHeight);
                    changed = true;
                }

                if (changed)
                {
                    // Fire ScrollChange event
                    var args = new ScrollChangedEventArgs(
                        new Vector(HorizontalOffset, VerticalOffset),
                        new Vector(HorizontalOffset - oldActualHorizontalOffset, VerticalOffset - oldActualVerticalOffset),
                        new Size(ExtentWidth, ExtentHeight),
                        new Vector(ExtentWidth - oldExtentWidth, ExtentHeight - oldExtentHeight),
                        new Size(ViewportWidth, ViewportHeight),
                        new Vector(ViewportWidth - oldViewportWidth, ViewportHeight - oldViewportHeight))
                    {
                        RoutedEvent = ScrollChangedEvent,
                        Source = this,
                    };

                    try
                    {
                        OnScrollChanged(args);
                    }
                    finally
                    {
                        //
                        // Disconnect the layout listener.
                        //
                        ClearLayoutUpdatedHandler();
                    }

                    return;
                }
            }

            ClearLayoutUpdatedHandler();
        }

        private void EnsureLayoutUpdatedHandler()
        {
            if (_layoutUpdatedHandler is null)
            {
                _layoutUpdatedHandler = new EventHandler(OnLayoutUpdated);
                LayoutUpdated += _layoutUpdatedHandler;
            }
            InvalidateArrange(); //can be that there is no outstanding need to do layout - make sure it is.
        }

        private void ClearLayoutUpdatedHandler()
        {
            // If queue is not empty - then we still need that handler to make sure queue is being processed.
            if (_layoutUpdatedHandler is not null && _queue.IsEmpty())
            {
                LayoutUpdated -= _layoutUpdatedHandler;
                _layoutUpdatedHandler = null;
            }
        }

        private enum Commands
        {
            Invalid,
            LineUp,
            LineDown,
            LineLeft,
            LineRight,
            PageUp,
            PageDown,
            PageLeft,
            PageRight,
            SetHorizontalOffset,
            SetVerticalOffset,
            MakeVisible,
        }

        private struct Command
        {
            internal Command(Commands code, double param, MakeVisibleParams mvp)
            {
                Code = code;
                Param = param;
                MakeVisibleParam = mvp;
            }

            internal Commands Code;
            internal double Param;
            internal MakeVisibleParams MakeVisibleParam;
        }

        private sealed class MakeVisibleParams
        {
            internal MakeVisibleParams(UIElement child, Rect targetRect)
            {
                Child = child;
                TargetRect = targetRect;
            }

            internal readonly UIElement Child;
            internal readonly Rect TargetRect;
        }

        // implements ring buffer of commands
        private struct CommandQueue
        {
            private const int _capacity = 32;

            //returns false if capacity is used up and entry ignored
            internal void Enqueue(Command command)
            {
                if (_lastWritePosition == _lastReadPosition) //buffer is empty
                {
                    _array = new Command[_capacity];
                    _lastWritePosition = _lastReadPosition = 0;
                }

                if (!OptimizeCommand(command)) //regular insertion, if optimization didn't happen
                {
                    _lastWritePosition = (_lastWritePosition + 1) % _capacity;

                    if (_lastWritePosition == _lastReadPosition) //buffer is full
                    {
                        // throw away the oldest entry and continue to accumulate fresh input
                        _lastReadPosition = (_lastReadPosition + 1) % _capacity;
                    }

                    _array[_lastWritePosition] = command;
                }
            }

            // this tries to "merge" the incoming command with the accumulated queue
            // for example, if we get SetHorizontalOffset incoming, all "horizontal"
            // commands in the queue get removed and replaced with incoming one,
            // since horizontal position is going to end up at the specified offset anyways.
            private bool OptimizeCommand(Command command)
            {
                if (_lastWritePosition != _lastReadPosition) //buffer has something
                {
                    if ((command.Code == Commands.SetHorizontalOffset && _array[_lastWritePosition].Code == Commands.SetHorizontalOffset) ||
                        (command.Code == Commands.SetVerticalOffset && _array[_lastWritePosition].Code == Commands.SetVerticalOffset) ||
                        (command.Code == Commands.MakeVisible && _array[_lastWritePosition].Code == Commands.MakeVisible))
                    {
                        //if the last command was "set offset" or "make visible", simply replace it and
                        //don't insert new command
                        _array[_lastWritePosition].Param = command.Param;
                        _array[_lastWritePosition].MakeVisibleParam = command.MakeVisibleParam;
                        return true;
                    }
                }
                return false;
            }

            // returns Invalid command if there is no more commands
            internal Command Fetch()
            {
                if (_lastWritePosition == _lastReadPosition) //buffer is empty
                {
                    return new Command(Commands.Invalid, 0, null);
                }
                _lastReadPosition = (_lastReadPosition + 1) % _capacity;

                //array exists always if writePos != readPos
                Command command = _array[_lastReadPosition];

                if (_lastWritePosition == _lastReadPosition) //it was the last command
                {
                    _array = null; // make GC work. Hopefully the whole queue is processed in Gen0
                }
                return command;
            }

            internal bool IsEmpty() => _lastWritePosition == _lastReadPosition;

            private int _lastWritePosition;
            private int _lastReadPosition;
            private Command[] _array;
        }

        private sealed class PanHelper
        {
            private static PanHelper _current;
            private static readonly DispatcherTimer _recoveryTimer;

            private const double MaxInactivityPeriodMS = 3 * 1000;
            private const double RecoveryTimerIntervalMS = 2.0 / 3.0 * MaxInactivityPeriodMS;
            private const double MaxWaitForInertiaMS = 50;
            private const double MinScrollDelta = 5;
            private const double DecelerationRatio = 0.97;
            private const double VelocityThreshold = 0.5;
            private const double InertiaTimerIntervalMS = 1000.0 / 60;

            static PanHelper()
            {
                _recoveryTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(RecoveryTimerIntervalMS),
                };

                _recoveryTimer.Tick += new EventHandler(OnRecoverTimerTick);
            }

            public static bool IsPanning => _current?._isPanning ?? false;

            private static void OnRecoverTimerTick(object sender, EventArgs e)
            {
                if (_current is not PanHelper current)
                {
                    return;
                }

                if ((GetTime() - current._lastMoveTime).TotalMilliseconds > MaxInactivityPeriodMS)
                {
                    current.Cancel();
                }
            }

            private static void SetCurrent(PanHelper panHelper)
            {
                _current = panHelper;
                _recoveryTimer.IsEnabled = panHelper is not null;
            }

            private static DateTime GetTime() => DateTime.UtcNow;

            private readonly ScrollViewer _scrollViewer;
            private bool _isPanning;

            private Point _originPosition;
            private Point _previousPosition;
            private double _horizontalOffset;
            private double _verticalOffset;
            private double _velocityX;
            private double _velocityY;
            private DateTime _lastMoveTime;
            private DispatcherTimer _inertiaTimer;

            private bool IsHorizontalScrollBarVisible => _scrollViewer.ComputedHorizontalScrollBarVisibility == Visibility.Visible;
            private bool IsVerticalScrollBarVisible => _scrollViewer.ComputedVerticalScrollBarVisibility == Visibility.Visible;
            private bool IsEnabled => this == _current;

            public PanHelper(ScrollViewer scrollViewer)
            {
                Debug.Assert(scrollViewer is not null);
                _scrollViewer = scrollViewer;
                _scrollViewer.AddHandler(UnloadedEvent, new RoutedEventHandler(OnUnloaded), true);
            }

            public void HandleMouseLeftButtonDown(MouseButtonEventArgs e)
            {
                Cancel();

                if (e.IsTouchEvent &&
                    e.OriginalSource is UIElement el && el.AllowScrollOnTouchMove &&
                    !IsInNativeScroller(el) &&
                    (IsVerticalScrollBarVisible || IsHorizontalScrollBarVisible) &&
                    _scrollViewer.ScrollInfo is IScrollInfo isi &&
                    _current is null) // prevents scrolling multiple nested ScrollViewers
                {
                    SetCurrent(this);

                    _originPosition = _previousPosition = e.GetPosition(_scrollViewer);
                    _horizontalOffset = isi.HorizontalOffset;
                    _verticalOffset = isi.VerticalOffset;
                    _velocityX = 0;
                    _velocityY = 0;
                    _lastMoveTime = GetTime();
                }
            }

            public void HandleMouseMove(MouseEventArgs e)
            {
                if (e.OriginalSource is UIElement el && !el.AllowScrollOnTouchMove)
                {
                    Cancel();
                }

                if (!IsEnabled)
                {
                    return;
                }

                _lastMoveTime = GetTime();

                Point position = e.GetPosition(_scrollViewer);

                if (!_isPanning)
                {
                    _isPanning = Math.Abs(position.X - _originPosition.X) > MinScrollDelta ||
                                 Math.Abs(position.Y - _originPosition.Y) > MinScrollDelta;
                }

                if (_isPanning)
                {
                    Scroll(position);
                }
            }

            public void HandleMouseLeftButtonUp(MouseButtonEventArgs e)
            {
                if (!IsEnabled)
                {
                    return;
                }

                e.Handled = _isPanning;
                Cancel();

                if ((GetTime() - _lastMoveTime).TotalMilliseconds < MaxWaitForInertiaMS && CanScroll(_velocityX, _velocityY))
                {
                    StartScrollingInertia();
                }
            }

            private void Scroll(Point position)
            {
                if (IsHorizontalScrollBarVisible)
                {
                    double deltaX = _previousPosition.X - position.X;
                    _velocityX = deltaX;
                    _horizontalOffset += deltaX;
                    _scrollViewer.ScrollToHorizontalOffset(_horizontalOffset);
                }

                if (IsVerticalScrollBarVisible)
                {
                    double deltaY = _previousPosition.Y - position.Y;
                    _velocityY = deltaY;
                    _verticalOffset += deltaY;
                    _scrollViewer.ScrollToVerticalOffset(_verticalOffset);
                }

                _previousPosition = position;
            }

            private void StartScrollingInertia()
            {
                if (_inertiaTimer is null)
                {
                    _inertiaTimer = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromMilliseconds(InertiaTimerIntervalMS),
                    };

                    _inertiaTimer.Tick += new EventHandler(OnInertiaTimerTick);
                }

                _inertiaTimer.Tag = new ScrollData
                {
                    HorizontalOffset = _horizontalOffset,
                    VerticalOffset = _verticalOffset,
                    VelocityX = _velocityX,
                    VelocityY = _velocityY,
                };

                _inertiaTimer.Start();
            }

            private void OnInertiaTimerTick(object sender, EventArgs e)
            {
                var timer = (DispatcherTimer)sender;
                var scrollData = (ScrollData)timer.Tag;

                if (IsHorizontalScrollBarVisible)
                {
                    scrollData.HorizontalOffset += scrollData.VelocityX;
                    _scrollViewer.ScrollToHorizontalOffset(scrollData.HorizontalOffset);
                    scrollData.VelocityX *= DecelerationRatio;
                }

                if (IsVerticalScrollBarVisible)
                {
                    scrollData.VerticalOffset += scrollData.VelocityY;
                    _scrollViewer.ScrollToVerticalOffset(scrollData.VerticalOffset);
                    scrollData.VelocityY *= DecelerationRatio;
                }

                if (!CanScroll(scrollData.VelocityX, scrollData.VelocityY))
                {
                    timer.Stop();
                }
            }

            // The browser pans native scrollers (and chains to the outer ones) by itself. As with nested managed
            // ScrollViewers, the innermost one that can scroll takes the touch.
            private bool IsInNativeScroller(UIElement element)
            {
                for (DependencyObject d = element; d is not null; d = VisualTreeHelper.GetParent(d))
                {
                    if (d is INativeScrollInfo { CanNativelyScroll: true })
                    {
                        return true;
                    }

                    if (d == _scrollViewer)
                    {
                        break;
                    }
                }

                return _scrollViewer.ScrollInfo is INativeScrollInfo { IsNativeScrolling: true };
            }

            private void OnUnloaded(object sender, RoutedEventArgs e) => Cancel();

            private void Cancel()
            {
                if (IsEnabled)
                {
                    SetCurrent(null);
                }

                _isPanning = false;
                _inertiaTimer?.Stop();
            }

            private bool CanScroll(double velocityX, double velocityY)
            {
                bool canScrollH = Math.Abs(velocityX) >= VelocityThreshold && IsHorizontalScrollBarVisible;
                bool canScrollV = Math.Abs(velocityY) >= VelocityThreshold && IsVerticalScrollBarVisible;

                return canScrollH || canScrollV;
            }

            private sealed class ScrollData
            {
                public double HorizontalOffset;
                public double VerticalOffset;
                public double VelocityX;
                public double VelocityY;
            }
        }
    }
}
