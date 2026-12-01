// (c) Copyright Microsoft Corporation. 
// This source is subject to the Microsoft Public License (Ms-PL).
// Please see http://go.microsoft.com/fwlink/?LinkID=131993 for details.
// All other rights reserved.

using OpenSilver.Internal;
using OpenSilver.Internal.Commands;
using System.Diagnostics;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Controls
{
    /// <summary>
    /// Represents a control that lets the user select from a range of values by moving
    /// a <see cref="Thumb"/> control along a track.
    /// </summary>
    [TemplatePart(Name = ElementHorizontalTemplateName, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = ElementHorizontalLargeIncreaseName, Type = typeof(RepeatButton))]
    [TemplatePart(Name = ElementHorizontalLargeDecreaseName, Type = typeof(RepeatButton))]
    [TemplatePart(Name = ElementHorizontalThumbName, Type = typeof(Thumb))]
    [TemplatePart(Name = ElementVerticalTemplateName, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = ElementVerticalLargeIncreaseName, Type = typeof(RepeatButton))]
    [TemplatePart(Name = ElementVerticalLargeDecreaseName, Type = typeof(RepeatButton))]
    [TemplatePart(Name = ElementVerticalThumbName, Type = typeof(Thumb))]
    [TemplateVisualState(Name = VisualStates.StateNormal, GroupName = VisualStates.GroupCommon)]
    [TemplateVisualState(Name = VisualStates.StateMouseOver, GroupName = VisualStates.GroupCommon)]
    [TemplateVisualState(Name = VisualStates.StateDisabled, GroupName = VisualStates.GroupCommon)]
    [TemplateVisualState(Name = VisualStates.StateUnfocused, GroupName = VisualStates.GroupFocus)]
    [TemplateVisualState(Name = VisualStates.StateFocused, GroupName = VisualStates.GroupFocus)]
    public class Slider : RangeBase
    {
        static Slider()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Slider), new PropertyMetadata(typeof(Slider)));
            IsEnabledProperty.OverrideMetadata(typeof(Slider), new PropertyMetadata(OnIsEnabledChanged));

            // Register Event Handler for the Thumb
            EventManager.RegisterClassHandler<Slider>(Thumb.DragStartedEvent, new DragStartedEventHandler(OnThumbDragStarted));
            EventManager.RegisterClassHandler<Slider>(Thumb.DragDeltaEvent, new DragDeltaEventHandler(OnThumbDragDelta));
            EventManager.RegisterClassHandler<Slider>(Thumb.DragCompletedEvent, new DragCompletedEventHandler(OnThumbDragCompleted));

            EventManager.RegisterClassHandler<Slider>(ButtonBase.ClickEvent, new RoutedEventHandler(OnLargeButtonClicked));

            EventManager.RegisterClassHandler<Slider>(SizeChangedEvent, new SizeChangedEventHandler(OnSizeChanged));

            DecreaseSmall = new RoutedCommand("DecreaseSmall", typeof(Slider));
            IncreaseSmall = new RoutedCommand("IncreaseSmall", typeof(Slider));
            DecreaseLarge = new RoutedCommand("DecreaseLarge", typeof(Slider));
            IncreaseLarge = new RoutedCommand("IncreaseLarge", typeof(Slider));
            MinimizeValue = new RoutedCommand("MinimizeValue", typeof(Slider));
            MaximizeValue = new RoutedCommand("MaximizeValue", typeof(Slider));

            CommandHelpers.RegisterCommandHandler(
                typeof(Slider),
                IncreaseLarge,
                new ExecutedRoutedEventHandler(OnIncreaseLargeCommand),
                new SliderGesture(Key.PageUp, Key.PageDown, false));

            CommandHelpers.RegisterCommandHandler(
                typeof(Slider),
                DecreaseLarge,
                new ExecutedRoutedEventHandler(OnDecreaseLargeCommand),
                new SliderGesture(Key.PageDown, Key.PageUp, false));

            CommandHelpers.RegisterCommandHandler(
                typeof(Slider),
                IncreaseSmall,
                new ExecutedRoutedEventHandler(OnIncreaseSmallCommand),
                new SliderGesture(Key.Up, Key.Down, false),
                new SliderGesture(Key.Right, Key.Left, true));

            CommandHelpers.RegisterCommandHandler(
                typeof(Slider),
                DecreaseSmall,
                new ExecutedRoutedEventHandler(OnDecreaseSmallCommand),
                new SliderGesture(Key.Down, Key.Up, false),
                new SliderGesture(Key.Left, Key.Right, true));

            CommandHelpers.RegisterCommandHandler(
                typeof(Slider),
                MinimizeValue,
                new ExecutedRoutedEventHandler(OnMinimizeValueCommand),
                new KeyGesture(Key.Home));

            CommandHelpers.RegisterCommandHandler(
                typeof(Slider),
                MaximizeValue,
                new ExecutedRoutedEventHandler(OnMaximizeValueCommand),
                new KeyGesture(Key.End));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Slider"/> class.
        /// </summary> 
        public Slider() { }

        /// <summary>
        /// Gets a command that decreases the value of the <see cref="Slider"/> by the same amount as the 
        /// <see cref="RangeBase.SmallChange"/> property.
        /// </summary>
        /// <returns>
        /// The <see cref="RoutedCommand"/> that decreases the value of the <see cref="Slider"/> by the same 
        /// amount as the <see cref="RangeBase.SmallChange"/> property. The default <see cref="InputGesture"/> 
        /// objects are <see cref="Key.Down"/> and <see cref="Key.Left"/>.
        /// </returns>
        public static RoutedCommand DecreaseSmall { get; }

        /// <summary>
        /// Gets a command that increases the value of the <see cref="Slider"/> by the same amount as the 
        /// <see cref="RangeBase.SmallChange"/> property.
        /// </summary>
        /// <returns>
        /// Returns the <see cref="RoutedCommand"/> that increases the value of the slider by the same 
        /// amount as the <see cref="RangeBase.SmallChange"/> property. The default <see cref="InputGesture"/>
        /// objects for this command are <see cref="Key.Up"/> and <see cref="Key.Right"/>.
        /// </returns>
        public static RoutedCommand IncreaseSmall { get; }

        /// <summary>
        /// Gets a command that decreases the value of the <see cref="Slider"/> by the same amount as the
        /// <see cref="RangeBase.LargeChange" /> property.
        /// </summary>
        /// <returns>
        /// The <see cref="RoutedCommand"/> that decreases the value of the <see cref="Slider"/> by the same 
        /// amount as the <see cref="RangeBase.LargeChange"/> property. The default <see cref="InputGesture"/> 
        /// is <see cref="Key.PageDown"/>.
        /// </returns>
        public static RoutedCommand DecreaseLarge { get; }

        /// <summary>
        /// Gets a command that increases the value of the <see cref="Slider"/> by the same amount as the 
        /// <see cref="RangeBase.LargeChange"/> property.
        /// </summary>
        /// <returns>
        /// The <see cref="RoutedCommand"/> that increases the value of the <see cref="Slider"/> by the same 
        /// amount as the <see cref="RangeBase.LargeChange"/> property. The default <see cref="InputGesture"/> 
        /// for this command is <see cref="Key.PageUp"/>.
        /// </returns>
        public static RoutedCommand IncreaseLarge { get; }

        /// <summary>
        /// Gets a command that sets the <see cref="RangeBase.Value"/> to the <see cref="RangeBase.Minimum"/> value.
        /// </summary>
        /// <returns>
        /// The <see cref="RoutedCommand"/> to use. The default is <see cref="Key.Home"/>.
        /// </returns>
        public static RoutedCommand MinimizeValue { get; }

        /// <summary>
        /// Gets a command that sets the <see cref="RangeBase.Value"/> to the <see cref="RangeBase.Maximum"/> value.
        /// </summary>
        /// <returns>
        /// The <see cref="RoutedCommand"/> to use. The default is <see cref="Key.End"/>.
        /// </returns>
        public static RoutedCommand MaximizeValue { get; }

        /// <summary>
        /// Builds the visual tree for the <see cref="Slider"/> control when a
        /// new template is applied.
        /// </summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // Get the parts
            ElementHorizontalTemplate = GetTemplateChild(ElementHorizontalTemplateName) as FrameworkElement;
            ElementHorizontalLargeIncrease = GetTemplateChild(ElementHorizontalLargeIncreaseName) as RepeatButton;
            ElementHorizontalLargeDecrease = GetTemplateChild(ElementHorizontalLargeDecreaseName) as RepeatButton;
            ElementHorizontalThumb = GetTemplateChild(ElementHorizontalThumbName) as Thumb;
            ElementVerticalTemplate = GetTemplateChild(ElementVerticalTemplateName) as FrameworkElement;
            ElementVerticalLargeIncrease = GetTemplateChild(ElementVerticalLargeIncreaseName) as RepeatButton;
            ElementVerticalLargeDecrease = GetTemplateChild(ElementVerticalLargeDecreaseName) as RepeatButton;
            ElementVerticalThumb = GetTemplateChild(ElementVerticalThumbName) as Thumb;

            ElementHorizontalLargeDecrease?.Command = DecreaseLarge;
            ElementHorizontalLargeIncrease?.Command = IncreaseLarge;
            ElementVerticalLargeDecrease?.Command = DecreaseLarge;
            ElementVerticalLargeIncrease?.Command = IncreaseLarge;

            // Updating states for parts where properties might have been updated through 
            // XAML before the template was loaded. 
            OnOrientationChanged();
            ChangeVisualState(false);
        }

        /// <summary>
        /// Returns a <see cref="SliderAutomationPeer"/> object for use by the automation 
        /// infrastructure.
        /// </summary>
        /// <returns>
        /// A <see cref="SliderAutomationPeer"/> object for use by the slider control.
        /// </returns>
        protected override AutomationPeer OnCreateAutomationPeer()
            => new SliderAutomationPeer(this);

        /// <summary>
        /// Gets or sets the orientation of a <see cref="Slider"/>.
        /// </summary>
        /// <returns>
        /// One of the <see cref="Orientation"/> values. The default is <see cref="Orientation.Horizontal"/>.
        /// </returns>
        public Orientation Orientation
        {
            get { return (Orientation)GetValue(OrientationProperty); }
            set { SetValueInternal(OrientationProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="Orientation"/> dependency property.
        /// </summary> 
        public static readonly DependencyProperty OrientationProperty =
            DependencyProperty.Register(
                nameof(Orientation),
                typeof(Orientation),
                typeof(Slider),
                new PropertyMetadata(Orientation.Horizontal, OnOrientationPropertyChanged),
                ScrollBar.IsValidOrientation);

        /// <summary> 
        /// OrientationProperty property changed handler. 
        /// </summary>
        /// <param name="d">Slider that changed Orientation.</param> 
        /// <param name="e">DependencyPropertyChangedEventArgs.</param>
        private static void OnOrientationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            Slider s = d as Slider;
            Debug.Assert(s != null);

            s.OnOrientationChanged();
        }

        /// <summary>
        /// Gets a value indicating whether the slider control has focus.
        /// </summary>
        /// <returns>
        /// true if the slider control has focus; otherwise, false. The default is false.
        /// </returns>
        public new bool IsFocused
        {
            get { return (bool)GetValue(IsFocusedProperty); }
            internal set { SetValueInternal(IsFocusedPropertyKey, value); }
        }

        private new static readonly DependencyPropertyKey IsFocusedPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(IsFocused),
                typeof(bool),
                typeof(Slider),
                new PropertyMetadata(OnIsFocusedPropertyChanged));

        /// <summary>
        /// Identifies the <see cref="IsFocused"/> dependency property.
        /// </summary> 
        public new static readonly DependencyProperty IsFocusedProperty = IsFocusedPropertyKey.DependencyProperty;

        /// <summary>
        /// IsFocusedProperty property changed handler. 
        /// </summary> 
        /// <param name="d">Slider that changed IsFocused.</param>
        /// <param name="e">DependencyPropertyChangedEventArgs.</param> 
        private static void OnIsFocusedPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            Slider s = d as Slider;
            Debug.Assert(s != null);

            s.OnIsFocusChanged(e);
        }

        /// <summary> 
        /// Called when the IsFocused property changes.
        /// </summary>
        /// <param name="e"> 
        /// The data for DependencyPropertyChangedEventArgs.
        /// </param>
        internal virtual void OnIsFocusChanged(DependencyPropertyChangedEventArgs e)
        {
            UpdateVisualState();
        }
        
        /// <summary>
        /// Gets or sets a value that indicates the direction of increasing value.
        /// </summary>
        /// <returns>
        /// true if the direction of increasing value is to the left for a horizontal slider
        /// or down for a vertical slider; otherwise, false. The default is false.
        /// </returns>
        public bool IsDirectionReversed
        {
            get { return (bool)GetValue(IsDirectionReversedProperty); }
            set { SetValueInternal(IsDirectionReversedProperty, value); }
        }

        /// <summary> 
        /// Identifies the <see cref="IsDirectionReversed"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsDirectionReversedProperty =
            DependencyProperty.Register(
                nameof(IsDirectionReversed),
                typeof(bool),
                typeof(Slider),
                new PropertyMetadata(OnIsDirectionReversedChanged));

        /// <summary> 
        /// IsDirectionReversedProperty property changed handler.
        /// </summary> 
        /// <param name="d">Slider that changed IsDirectionReversed.</param>
        /// <param name="e">DependencyPropertyChangedEventArgs.</param>
        private static void OnIsDirectionReversedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            Slider s = d as Slider;
            Debug.Assert(s != null);

            s.UpdateTrackLayout();

        }

        /// <summary>
        /// Identifies the <see cref="TickPlacement"/> dependency property.
        /// </summary>
        [OpenSilver.NotImplemented]
        public static readonly DependencyProperty TickPlacementProperty =
            DependencyProperty.Register(
                nameof(TickPlacement),
                typeof(TickPlacement),
                typeof(Slider),
                new FrameworkPropertyMetadata(TickPlacement.None),
                IsValidTickPlacement);

        [OpenSilver.NotImplemented]
        public TickPlacement TickPlacement
        {
            get => (TickPlacement)GetValue(TickPlacementProperty);
            set => SetValueInternal(TickPlacementProperty, value);
        }

        private static bool IsValidTickPlacement(object o)
        {
            TickPlacement value = (TickPlacement)o;
            return value == TickPlacement.None ||
                   value == TickPlacement.TopLeft ||
                   value == TickPlacement.BottomRight ||
                   value == TickPlacement.Both;
        }

        /// <summary>
        /// Identifies the <see cref="IsSnapToTickEnabled"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsSnapToTickEnabledProperty =
            DependencyProperty.Register(
                nameof(IsSnapToTickEnabled),
                typeof(bool),
                typeof(Slider),
                new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        /// <summary>
        /// Gets or sets a value that indicates whether the slider snaps to tick marks (WPF compatibility).
        /// </summary>
        [OpenSilver.NotImplemented]
        public bool IsSnapToTickEnabled
        {
            get => (bool)GetValue(IsSnapToTickEnabledProperty);
            set => SetValueInternal(IsSnapToTickEnabledProperty, value);
        }

        /// <summary> 
        /// Called when the IsEnabled property changes.
        /// </summary> 
        /// <param name="d">Source of the event </param>
        /// <param name="e">Property changed args</param>
        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((Slider)d).UpdateVisualState();
        }

        /// <summary>
        /// Updates the current position of the <see cref="Slider"/> when the <see cref="RangeBase.Value"/>
        /// property changes.
        /// </summary>
        /// <param name="oldValue">
        /// The old <see cref="RangeBase.Value"/> of the <see cref="Slider"/>.
        /// </param>
        /// <param name="newValue">
        /// The new <see cref="RangeBase.Value"/> of the <see cref="Slider"/>.
        /// </param>
        protected override void OnValueChanged(double oldValue, double newValue)
        {
            base.OnValueChanged(oldValue, newValue);
            UpdateTrackLayout();
        }
        
        /// <summary>
        /// Called when the <see cref="RangeBase.Minimum"/> property changes.
        /// </summary>
        /// <param name="oldMinimum">
        /// Old value of the <see cref="RangeBase.Minimum"/> property.
        /// </param>
        /// <param name="newMinimum">
        /// New value of the <see cref="RangeBase.Minimum"/> property.
        /// </param>
        protected override void OnMinimumChanged(double oldMinimum, double newMinimum)
        {
            base.OnMinimumChanged(oldMinimum, newMinimum);
            UpdateTrackLayout();
        }

        /// <summary>
        /// Called when the <see cref="RangeBase.Maximum"/> property changes.
        /// </summary>
        /// <param name="oldMaximum">
        /// Old value of the <see cref="RangeBase.Maximum"/> property.
        /// </param>
        /// <param name="newMaximum">
        /// New value of the <see cref="RangeBase.Maximum"/> property.
        /// </param>
        protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
        {
            base.OnMaximumChanged(oldMaximum, newMaximum);
            UpdateTrackLayout();
        }

        /// <summary>
        /// Provides class handling <see cref="UIElement.MouseEnter"/> event.
        /// </summary>
        /// <param name="e">
        /// A <see cref="MouseEventArgs"/> that contains the event data.
        /// </param>
        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            if ((Orientation == Orientation.Horizontal && ElementHorizontalThumb != null && !ElementHorizontalThumb.IsDragging) ||
                (Orientation == Orientation.Vertical && ElementVerticalThumb != null && !ElementVerticalThumb.IsDragging))
            {
                UpdateVisualState();
            }
        }

        /// <summary>
        /// Provides class handling for the <see cref="UIElement.MouseLeave"/> event.
        /// </summary>
        /// <param name="e">
        /// A <see cref="MouseEventArgs"/> that contains the event data.
        /// </param>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if ((Orientation == Orientation.Horizontal && ElementHorizontalThumb != null && !ElementHorizontalThumb.IsDragging) ||
                (Orientation == Orientation.Vertical && ElementVerticalThumb != null && !ElementVerticalThumb.IsDragging))
            {
                UpdateVisualState();
            }
        }

        /// <summary>
        /// Provides class handling for the <see cref="UIElement.MouseLeftButtonDown"/> event.
        /// </summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (e.Handled)
            {
                return;
            }
            e.Handled = true;
            Focus();
            CaptureMouse();
        }

        /// <summary>
        /// Responds to the MouseLeftButtonUp event. 
        /// </summary>
        /// <param name="e">The event data for the MouseLeftButtonUp event.</param>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (e.Handled)
            {
                return;
            }
            e.Handled = true;
            ReleaseMouseCapture();
            UpdateVisualState();
        }

        /// <summary>
        /// Provides class handling for the <see cref="UIElement.KeyDown"/> event.
        /// </summary>
        /// <param name="e">
        /// A <see cref="KeyEventArgs"/> that contains the event data.
        /// </param>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
        }

        /// <summary>
        /// Provides class handling for the <see cref="UIElement.GotFocus"/> event.
        /// </summary>
        /// <param name="e">
        /// A <see cref="RoutedEventArgs"/> that contains the event data.
        /// </param>
        protected override void OnGotFocus(RoutedEventArgs e)
        {
            base.OnGotFocus(e);
            IsFocused = true;
        }

        /// <summary>
        /// Provides class handling for the <see cref="UIElement.LostFocus"/> event.
        /// </summary>
        /// <param name="e">
        /// A <see cref="RoutedEventArgs"/> that contains the event data.
        /// </param>
        protected override void OnLostFocus(RoutedEventArgs e)
        {
            base.OnLostFocus(e);
            IsFocused = false;
        }

        /// <summary>
        /// Update the current visual state of the slider. 
        /// </summary> 
        internal void UpdateVisualState()
        {
            ChangeVisualState(true);
        }

        /// <summary>
        /// Change to the correct visual state for the Slider.
        /// </summary> 
        /// <param name="useTransitions"> 
        /// true to use transitions when updating the visual state, false to
        /// snap directly to the new visual state. 
        /// </param>
        internal void ChangeVisualState(bool useTransitions)
        {
            if (!IsEnabled)
            {
                VisualStates.GoToState(this, useTransitions, VisualStates.StateDisabled, VisualStates.StateNormal);
            }
            else if (IsMouseOver)
            {
                VisualStates.GoToState(this, useTransitions, VisualStates.StateMouseOver, VisualStates.StateNormal);
            }
            else
            {
                VisualStates.GoToState(this, useTransitions, VisualStates.StateNormal);
            }

            if (IsFocused && IsEnabled)
            {
                VisualStates.GoToState(this, useTransitions, VisualStates.StateFocused, VisualStates.StateUnfocused);
            }
            else
            {
                VisualStates.GoToState(this, useTransitions, VisualStates.StateUnfocused);
            }
        }

        /// <summary>
        /// Provides class handling for the <see cref="Thumb.DragStarted"/> event that occurs when 
        /// the user starts to drag the <see cref="Thumb"/> of the <see cref="Slider"/>.
        /// </summary>
        /// <param name="e">
        /// The event data.
        /// </param>
        protected virtual void OnThumbDragStarted(DragStartedEventArgs e)
        {
            Focus();

            this._dragValue = this.Value;
        }

        /// <summary>
        /// Provides class handling for the <see cref="Thumb.DragDelta"/> event that occurs when 
        /// the user drags the <see cref="Thumb"/> of the <see cref="Slider"/>.
        /// </summary> 
        /// <param name="e">
        /// The event data.
        /// </param> 
        protected virtual void OnThumbDragDelta(DragDeltaEventArgs e)
        {
            double offset = 0;

            if (Orientation == Orientation.Horizontal && ElementHorizontalThumb != null)
            {
                offset = e.HorizontalChange / (ActualWidth - ElementHorizontalThumb.ActualWidth) * (Maximum - Minimum);
            }
            else if (Orientation == Orientation.Vertical && ElementVerticalThumb != null)
            {
                offset = -e.VerticalChange / (ActualHeight - ElementVerticalThumb.ActualHeight) * (Maximum - Minimum);
            }

            if (!double.IsNaN(offset) && !double.IsInfinity(offset))
            {
                _dragValue += IsDirectionReversed ? -offset : offset;

                double newValue = Math.Min(Maximum, Math.Max(Minimum, _dragValue));

                if (newValue != Value)
                {
                    Value = newValue;
                }
            }
        }

        /// <summary>
        /// Provides class handling for the <see cref="Thumb.DragCompleted"/> event that occurs 
        /// when the user stops dragging the <see cref="Thumb"/> of the <see cref="Slider"/>.
        /// </summary>
        /// <param name="e">
        /// The event data.
        /// </param>
        protected virtual void OnThumbDragCompleted(DragCompletedEventArgs e) { }

        /// <summary>
        /// Responds to a <see cref="DecreaseSmall"/> command.
        /// </summary>
        protected virtual void OnDecreaseSmall() => Value -= SmallChange;

        /// <summary>
        /// Responds to an <see cref="IncreaseSmall"/> command.
        /// </summary>
        protected virtual void OnIncreaseSmall() => Value += SmallChange;

        /// <summary>
        /// Responds to the <see cref="DecreaseLarge"/> command.
        /// </summary>
        protected virtual void OnDecreaseLarge() => Value -= LargeChange;

        /// <summary>
        /// Responds to an <see cref="IncreaseLarge"/> command.
        /// </summary>
        protected virtual void OnIncreaseLarge() => Value += LargeChange;

        /// <summary>
        /// Responds to a <see cref="MinimizeValue"/> command.
        /// </summary>
        protected virtual void OnMinimizeValue() => Value = Minimum;

        /// <summary>
        /// Responds to the <see cref="MaximizeValue"/> command.
        /// </summary>
        protected virtual void OnMaximizeValue() => Value = Maximum;

        /// <summary>
        /// This code will run whenever Orientation changes, to change the template 
        /// being used to display this control.
        /// </summary>
        internal virtual void OnOrientationChanged()
        {
            if (ElementHorizontalTemplate != null)
            {
                ElementHorizontalTemplate.Visibility = (Orientation == Orientation.Horizontal ? Visibility.Visible : Visibility.Collapsed);
            }
            if (ElementVerticalTemplate != null)
            {
                ElementVerticalTemplate.Visibility = (Orientation == Orientation.Horizontal ? Visibility.Collapsed : Visibility.Visible);
            }
            UpdateTrackLayout();
        }

        /// <summary>
        /// This method will take the current min, max, and value to
        /// calculate and layout the current control measurements. 
        /// </summary>
        internal virtual void UpdateTrackLayout()
        {
            double maximum = Maximum;
            double minimum = Minimum;
            double value = Value;
            double multiplier = 1 - (maximum - value) / (maximum - minimum);

            Grid templateGrid = (Orientation == Orientation.Horizontal) ? (ElementHorizontalTemplate as Grid) : (ElementVerticalTemplate as Grid);
            if (templateGrid != null)
            {
                if (Orientation == Orientation.Horizontal)
                {
                    if (templateGrid.ColumnDefinitions != null && templateGrid.ColumnDefinitions.InternalCount == 3)
                    {
                        templateGrid.ColumnDefinitions[0].Width = new GridLength(1, IsDirectionReversed ? GridUnitType.Star : GridUnitType.Auto);
                        templateGrid.ColumnDefinitions[2].Width = new GridLength(1, IsDirectionReversed ? GridUnitType.Auto : GridUnitType.Star);
                        if (ElementHorizontalLargeDecrease != null)
                        {
                            ElementHorizontalLargeDecrease.SetValueInternal(Grid.ColumnProperty, IsDirectionReversed ? 2 : 0);
                        }
                        if (ElementHorizontalLargeIncrease != null)
                        {
                            ElementHorizontalLargeIncrease.SetValueInternal(Grid.ColumnProperty, IsDirectionReversed ? 0 : 2);
                        }
                    }

                    if (ElementHorizontalLargeDecrease != null && ElementHorizontalThumb != null)
                    {
                        ElementHorizontalLargeDecrease.Width = Math.Max(0, multiplier * (ActualWidth - ElementHorizontalThumb.ActualWidth));
                    }
                }
                else
                {
                    if (templateGrid.RowDefinitions != null && templateGrid.RowDefinitions.InternalCount == 3)
                    {
                        templateGrid.RowDefinitions[0].Height = new GridLength(1, IsDirectionReversed ? GridUnitType.Auto : GridUnitType.Star);
                        templateGrid.RowDefinitions[2].Height = new GridLength(1, IsDirectionReversed ? GridUnitType.Star : GridUnitType.Auto);
                        if (ElementVerticalLargeDecrease != null)
                        {
                            ElementVerticalLargeDecrease.SetValueInternal(Grid.RowProperty, IsDirectionReversed ? 0 : 2);
                        }
                        if (ElementVerticalLargeIncrease != null)
                        {
                            ElementVerticalLargeIncrease.SetValueInternal(Grid.RowProperty, IsDirectionReversed ? 2 : 0);
                        }
                    }

                    if (ElementVerticalLargeDecrease != null && ElementVerticalThumb != null)
                    {
                        ElementVerticalLargeDecrease.Height = multiplier * (ActualHeight - ElementVerticalThumb.ActualHeight);
                    }
                }
            }
        }

        private static void OnThumbDragStarted(object sender, DragStartedEventArgs e) => ((Slider)sender).OnThumbDragStarted(e);

        private static void OnThumbDragDelta(object sender, DragDeltaEventArgs e) => ((Slider)sender).OnThumbDragDelta(e);

        private static void OnThumbDragCompleted(object sender, DragCompletedEventArgs e) => ((Slider)sender).OnThumbDragCompleted(e);

        private static void OnLargeButtonClicked(object sender, RoutedEventArgs e)
        {
            var slider = (Slider)sender;

            if (e.OriginalSource == slider.ElementHorizontalLargeDecrease ||
                e.OriginalSource == slider.ElementHorizontalLargeIncrease ||
                e.OriginalSource == slider.ElementVerticalLargeDecrease ||
                e.OriginalSource == slider.ElementVerticalLargeIncrease)
            {
                slider.Focus();
            }
        }

        private static void OnSizeChanged(object sender, SizeChangedEventArgs e) => ((Slider)sender).UpdateTrackLayout();

        private static void OnDecreaseSmallCommand(object sender, ExecutedRoutedEventArgs e) => ((Slider)sender).OnDecreaseSmall();

        private static void OnIncreaseSmallCommand(object sender, ExecutedRoutedEventArgs e) => ((Slider)sender).OnIncreaseSmall();

        private static void OnDecreaseLargeCommand(object sender, ExecutedRoutedEventArgs e) => ((Slider)sender).OnDecreaseLarge();

        private static void OnIncreaseLargeCommand(object sender, ExecutedRoutedEventArgs e) => ((Slider)sender).OnIncreaseLarge();

        private static void OnMinimizeValueCommand(object sender, ExecutedRoutedEventArgs e) => ((Slider)sender).OnMinimizeValue();

        private static void OnMaximizeValueCommand(object sender, ExecutedRoutedEventArgs e) => ((Slider)sender).OnMaximizeValue();

        /// <summary> 
        /// Horizontal template root
        /// </summary>
        internal virtual FrameworkElement ElementHorizontalTemplate { get; set; }
        internal const string ElementHorizontalTemplateName = "HorizontalTemplate";

        /// <summary> 
        /// Large increase repeat button 
        /// </summary>
        internal virtual RepeatButton ElementHorizontalLargeIncrease { get; set; }
        internal const string ElementHorizontalLargeIncreaseName = "HorizontalTrackLargeChangeIncreaseRepeatButton";

        /// <summary> 
        /// Large decrease repeat button
        /// </summary>
        internal virtual RepeatButton ElementHorizontalLargeDecrease { get; set; }
        internal const string ElementHorizontalLargeDecreaseName = "HorizontalTrackLargeChangeDecreaseRepeatButton";

        /// <summary> 
        /// Thumb for dragging track
        /// </summary>
        internal virtual Thumb ElementHorizontalThumb { get; set; }
        internal const string ElementHorizontalThumbName = "HorizontalThumb";

        /// <summary> 
        /// Vertical template root 
        /// </summary>
        internal virtual FrameworkElement ElementVerticalTemplate { get; set; }
        internal const string ElementVerticalTemplateName = "VerticalTemplate";

        /// <summary> 
        /// Large increase repeat button
        /// </summary>
        internal virtual RepeatButton ElementVerticalLargeIncrease { get; set; }
        internal const string ElementVerticalLargeIncreaseName = "VerticalTrackLargeChangeIncreaseRepeatButton";

        /// <summary> 
        /// Large decrease repeat button
        /// </summary>
        internal virtual RepeatButton ElementVerticalLargeDecrease { get; set; }
        internal const string ElementVerticalLargeDecreaseName = "VerticalTrackLargeChangeDecreaseRepeatButton";

        /// <summary> 
        /// Thumb for dragging track 
        /// </summary>
        internal virtual Thumb ElementVerticalThumb { get; set; }
        internal const string ElementVerticalThumbName = "VerticalThumb";

        /// <summary> 
        /// Accumulates drag offsets in case the mouse drags off the end of the track.
        /// </summary>
        private double _dragValue;

        private sealed class SliderGesture : InputGesture
        {
            private readonly Key _normal;
            private readonly Key _inverted;
            private readonly bool _forHorizontal;

            public SliderGesture(Key normal, Key inverted, bool forHorizontal)
            {
                _normal = normal;
                _inverted = inverted;
                _forHorizontal = forHorizontal;
            }

            /// <summary>
            /// Sees if the InputGesture matches the input associated with the inputEventArgs
            /// </summary>
            public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
            {
                if (inputEventArgs is KeyEventArgs keyEventArgs && targetElement is Slider slider && Keyboard.Modifiers == ModifierKeys.None)
                {
                    if (_normal == keyEventArgs.Key)
                    {
                        return !IsInverted(slider);
                    }

                    if (_inverted == keyEventArgs.Key)
                    {
                        return IsInverted(slider);
                    }
                }
                return false;
            }

            private bool IsInverted(Slider slider)
            {
                if (_forHorizontal)
                {
                    return slider.IsDirectionReversed != (slider.FlowDirection == FlowDirection.RightToLeft);
                }
                else
                {
                    return slider.IsDirectionReversed;
                }
            }
        }
    }
}
