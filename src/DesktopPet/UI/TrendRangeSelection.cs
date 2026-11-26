using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DesktopPet.UI;

/// <summary>Shared click/drag date selection for daily trend plots.</summary>
internal sealed class TrendRangeSelection
{
    private readonly Canvas _input;
    private readonly Canvas _overlay;
    private readonly Func<(Rect Plot, DateOnly Start, DateOnly End, bool Bars)?> _getPlot;
    private readonly Action<DateOnly, DateOnly> _apply;
    private DateOnly? _anchor;

    public TrendRangeSelection(Canvas input, Canvas overlay,
        Func<(Rect Plot, DateOnly Start, DateOnly End, bool Bars)?> getPlot,
        Action<DateOnly, DateOnly> apply)
    {
        _input = input;
        _overlay = overlay;
        _getPlot = getPlot;
        _apply = apply;
        input.MouseLeftButtonDown += OnMouseDown;
        input.MouseMove += OnMouseMove;
        input.MouseLeftButtonUp += OnMouseUp;
        input.LostMouseCapture += (_, _) => Cancel();
        input.IsVisibleChanged += (_, _) => { if (!input.IsVisible) Cancel(); };
        input.SizeChanged += (_, _) => Cancel();
        input.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || _anchor is null) return;
            Cancel();
            e.Handled = true;
        };
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_getPlot() is not { } plot || !plot.Plot.Contains(e.GetPosition(_input))) return;
        _input.Focus();
        if (!_input.CaptureMouse()) return;
        _anchor = DateAt(e.GetPosition(_input).X, plot);
        Draw(_anchor.Value, plot);
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_anchor is null) return;
        if (e.LeftButton != MouseButtonState.Pressed || _getPlot() is not { } plot)
        {
            Cancel();
            return;
        }
        Draw(DateAt(e.GetPosition(_input).X, plot), plot);
        e.Handled = true;
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_anchor is not { } anchor || _getPlot() is not { } plot) { Cancel(); return; }
        var date = DateAt(e.GetPosition(_input).X, plot);
        Cancel();
        e.Handled = true;
        _apply(anchor <= date ? anchor : date, anchor <= date ? date : anchor);
    }

    private static DateOnly DateAt(double x, (Rect Plot, DateOnly Start, DateOnly End, bool Bars) plot)
    {
        var span = plot.End.DayNumber - plot.Start.DayNumber;
        var ratio = Math.Clamp((x - plot.Plot.Left) / plot.Plot.Width, 0, 1);
        var offset = plot.Bars ? (int)Math.Floor(ratio * (span + 1)) : (int)Math.Round(ratio * span);
        return plot.Start.AddDays(Math.Clamp(offset, 0, span));
    }

    private void Draw(DateOnly date, (Rect Plot, DateOnly Start, DateOnly End, bool Bars) plot)
    {
        _overlay.Children.Clear();
        var start = _anchor!.Value <= date ? _anchor.Value : date;
        var end = _anchor.Value <= date ? date : _anchor.Value;
        var span = plot.End.DayNumber - plot.Start.DayNumber;
        var step = plot.Plot.Width / Math.Max(1, plot.Bars ? span + 1 : span);
        var left = span == 0 ? plot.Plot.Left : plot.Plot.Left + (start.DayNumber - plot.Start.DayNumber - (plot.Bars ? 0 : .5)) * step;
        var right = span == 0 ? plot.Plot.Right : plot.Plot.Left + (end.DayNumber - plot.Start.DayNumber + (plot.Bars ? 1 : .5)) * step;
        left = Math.Max(plot.Plot.Left, left);
        right = Math.Min(plot.Plot.Right, right);
        var band = new Rectangle
        {
            Width = Math.Max(1, right - left), Height = plot.Plot.Height,
            Fill = new SolidColorBrush(Color.FromArgb(48, 141, 122, 184)),
            Stroke = new SolidColorBrush(Color.FromRgb(141, 122, 184)), StrokeThickness = 1
        };
        Canvas.SetLeft(band, left);
        Canvas.SetTop(band, plot.Plot.Top);
        _overlay.Children.Add(band);
        var label = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(252, 250, 255)),
            Padding = new Thickness(7, 4, 7, 4), CornerRadius = new CornerRadius(6),
            Child = new TextBlock
            {
                Text = start == end ? $"{start:yyyy-MM-dd}" : $"{start:yyyy-MM-dd} ~ {end:yyyy-MM-dd}",
                Foreground = new SolidColorBrush(Color.FromRgb(101, 86, 127)), FontSize = 11
            }
        };
        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(label, Math.Clamp(left, 2, Math.Max(2, _overlay.ActualWidth - label.DesiredSize.Width - 2)));
        Canvas.SetTop(label, plot.Plot.Top + 4);
        _overlay.Children.Add(label);
    }

    private void Cancel()
    {
        _anchor = null;
        _overlay.Children.Clear();
        if (_input.IsMouseCaptured) _input.ReleaseMouseCapture();
    }
}
