using MH.Utils.BaseClasses;
using MH.Utils.Extensions;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace MH.UI.WPF.Controls;

public class RangeSlider : Control {
  private FrameworkElement? _sliderContainer;
  private FrameworkElement? _startArea;
  private FrameworkElement? _selectedArea;
  private FrameworkElement? _endArea;
  private Thumb? _startThumb, _endThumb;
  private bool _arrangeIsPending;

  public static readonly DependencyProperty RangeProperty = DependencyProperty.Register(
    nameof(Range), typeof(SelectionRange), typeof(RangeSlider),
    new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsArrange | FrameworkPropertyMetadataOptions.AffectsMeasure, _onRangePropertyChanged));
  public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
    nameof(Orientation), typeof(Orientation), typeof(RangeSlider), new(Orientation.Horizontal));
  public static readonly DependencyProperty TickFrequencyProperty = DependencyProperty.Register(
    nameof(TickFrequency), typeof(double), typeof(RangeSlider), new(1d));

  public SelectionRange? Range { get => (SelectionRange?)GetValue(RangeProperty); set => SetValue(RangeProperty, value); }
  public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
  public double TickFrequency { get => (double)GetValue(TickFrequencyProperty); set => SetValue(TickFrequencyProperty, value); }

  static RangeSlider() {
    EventManager.RegisterClassHandler(typeof(RangeSlider), Thumb.DragDeltaEvent, new DragDeltaEventHandler(_onThumbDragDelta));
    EventManager.RegisterClassHandler(typeof(RangeSlider), Thumb.DragCompletedEvent, new DragCompletedEventHandler(_onDragCompletedEvent));
  }

  public override void OnApplyTemplate() {
    base.OnApplyTemplate();

    _sliderContainer = GetTemplateChild("PART_SliderContainer") as FrameworkElement;
    if (_sliderContainer != null) _sliderContainer.PreviewMouseDown += _onSliderPreviewMouseDown;
    _startArea = GetTemplateChild("PART_StartArea") as FrameworkElement;
    _selectedArea = GetTemplateChild("PART_SelectedArea") as FrameworkElement;
    _endArea = GetTemplateChild("PART_EndArea") as FrameworkElement;
    _startThumb = GetTemplateChild("PART_StartThumb") as Thumb;
    _endThumb = GetTemplateChild("PART_EndThumb") as Thumb;

    IsVisibleChanged += delegate {
      if (!_arrangeIsPending) return;
      _arrangeIsPending = false;
      ArrangeOverride(RenderSize);
    };
  }

  protected override Size ArrangeOverride(Size bounds) {
    var arrangeSize = base.ArrangeOverride(bounds);
    if (!IsVisible) { _arrangeIsPending = true; return arrangeSize; }
    if (_startArea == null || _selectedArea == null || _endArea == null) return arrangeSize;

    var size = _sliderContainer?.ActualWidth ?? bounds.Width;
    var start = Range == null ? 0 : (Range.Start - Range.Min) / (Range.Max - Range.Min) * size;
    var end = Range == null ? size : (Range.End - Range.Min) / (Range.Max - Range.Min) * size;
    start = double.IsNaN(start) ? 0 : Math.Clamp(start, 0, size);
    end = double.IsNaN(end) ? size : Math.Clamp(end, start, size);
    var rectStart = new Rect(0, 0, start, bounds.Height);
    var rectSelected = new Rect(start, 0, end - start, bounds.Height);
    var rectEnd = new Rect(end, 0, size - end, bounds.Height);

    _startArea.Arrange(rectStart);
    _selectedArea.Arrange(rectSelected);
    _endArea.Arrange(rectEnd);
    _startThumb?.Arrange(rectStart);
    _endThumb?.Arrange(rectEnd);

    return arrangeSize;
  }

  protected override void OnKeyDown(KeyEventArgs e) {
    base.OnKeyDown(e);
    if (e.Handled || e.KeyboardDevice.Modifiers != ModifierKeys.None || Range is not { } range) return;

    var start = _startThumb?.IsKeyboardFocused == true;
    if (!start && _endThumb?.IsKeyboardFocused != true) return;

    var min = start ? range.Min : range.Start;
    var max = start ? range.End : range.Max;
    var current = start ? range.Start : range.End;
    if (min > max) return;

    double value;
    switch (e.Key) {
      case Key.Home:
        value = min;
        break;
      case Key.End:
        value = max;
        break;
      case Key.Left:
      case Key.Right:
      case Key.Down:
      case Key.Up:
        var tick = TickFrequency;
        if (!double.IsFinite(tick) || tick <= 0) return;
        var increase = e.Key is Key.Right or Key.Up;
        if ((e.Key is Key.Left or Key.Right) && FlowDirection == FlowDirection.RightToLeft)
          increase = !increase;
        value = Math.Clamp((current + (increase ? tick : -tick)).RoundTo(tick), min, max);
        break;
      default:
        return;
    }

    e.Handled = true;
    if (value == current) return;
    if (start) range.Start = value;
    else range.End = value;
    range.RaiseChanged();
  }

  private void _onSliderPreviewMouseDown(object sender, MouseButtonEventArgs e) {
    if (Range == null || _startThumb?.IsMouseOver == true || _endThumb?.IsMouseOver == true) return;

    var point = e.GetPosition(_sliderContainer);
    if (e.ChangedButton == MouseButton.Left)
      _moveThumbTo(point.X, true);
    else if (e.ChangedButton == MouseButton.Right)
      _moveThumbTo(point.X, false);

    e.Handled = true;
  }

  private void _moveThumbTo(double position, bool start) {
    var size = _sliderContainer?.ActualWidth ?? double.NaN;
    if (double.IsNaN(size) || !(size > 0)) return;
    var value = Math.Min(Range!.Max, Range.Min + (position / size) * (Range.Max - Range.Min)).RoundTo(TickFrequency);
        
    if (start) Range.Start = Math.Min(Range.End, value);
    else Range.End = Math.Max(Range.Start, value);

    ArrangeOverride(RenderSize);
    Range.RaiseChanged();
  }

  private static void _onDragCompletedEvent(object sender, DragCompletedEventArgs e) =>
    (sender as RangeSlider)?.Range?.RaiseChanged();

  private static void _onThumbDragDelta(object sender, DragDeltaEventArgs e) =>
    (sender as RangeSlider)?._onThumbDragDelta(e);

  private void _onThumbDragDelta(DragDeltaEventArgs e) {
    if (Range == null || e.OriginalSource is not Thumb thumb || _sliderContainer == null) return;
    var change = e.HorizontalChange / _sliderContainer.ActualWidth * (Range.Max - Range.Min);

    if (ReferenceEquals(thumb, _startThumb))
      Range.Start = Math.Max(Range.Min, Math.Min(Range.End, Range.Start + change)).RoundTo(TickFrequency);
    else if (ReferenceEquals(thumb, _endThumb))
      Range.End = Math.Min(Range.Max, Math.Max(Range.Start, Range.End + change)).RoundTo(TickFrequency);

    ArrangeOverride(RenderSize);
  }
  
  private static void _onRangePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
    if (d is not RangeSlider self) return;
    if (e.OldValue is SelectionRange oldRange) oldRange.PropertyChanged -= self._onAnyRangePropertyChanged;
    if (e.NewValue is SelectionRange newRange) newRange.PropertyChanged += self._onAnyRangePropertyChanged;
  }

  private void _onAnyRangePropertyChanged(object? sender, PropertyChangedEventArgs e) =>
    ArrangeOverride(RenderSize);
}
