using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace WindowsLive.Controls;

public sealed class DynamicIslandNotch : Grid
{
    public static readonly DependencyProperty EarFilletProperty =
        DependencyProperty.Register(nameof(EarFillet), typeof(double), typeof(DynamicIslandNotch),
            new PropertyMetadata(14.0, OnGeometryPropertyChanged));

    public static readonly DependencyProperty NotchCornerRadiusProperty =
        DependencyProperty.Register(nameof(NotchCornerRadius), typeof(double), typeof(DynamicIslandNotch),
            new PropertyMetadata(18.0, OnGeometryPropertyChanged));

    public static readonly DependencyProperty IsNotchModeProperty =
        DependencyProperty.Register(nameof(IsNotchMode), typeof(bool), typeof(DynamicIslandNotch),
            new PropertyMetadata(true, OnGeometryPropertyChanged));

    public static readonly DependencyProperty FillProperty =
        DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(DynamicIslandNotch),
            new PropertyMetadata(new SolidColorBrush(Color.FromArgb(255, 8, 8, 9)), OnVisualPropertyChanged));

    public static readonly DependencyProperty StrokeProperty =
        DependencyProperty.Register(nameof(Stroke), typeof(Brush), typeof(DynamicIslandNotch),
            new PropertyMetadata(new SolidColorBrush(Color.FromArgb(43, 255, 255, 255)), OnVisualPropertyChanged));

    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(DynamicIslandNotch),
            new PropertyMetadata(1.0, OnVisualPropertyChanged));

    private readonly Microsoft.UI.Xaml.Shapes.Path _shapePath = new();

    public double EarFillet
    {
        get => (double)GetValue(EarFilletProperty);
        set => SetValue(EarFilletProperty, value);
    }

    public double NotchCornerRadius
    {
        get => (double)GetValue(NotchCornerRadiusProperty);
        set => SetValue(NotchCornerRadiusProperty, value);
    }

    public bool IsNotchMode
    {
        get => (bool)GetValue(IsNotchModeProperty);
        set => SetValue(IsNotchModeProperty, value);
    }

    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public Brush Stroke
    {
        get => (Brush)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public DynamicIslandNotch()
    {
        _shapePath.Fill = Fill;
        _shapePath.Stroke = Stroke;
        _shapePath.StrokeThickness = StrokeThickness;
        _shapePath.IsHitTestVisible = false;
        Children.Add(_shapePath);
        SizeChanged += (_, _) => RebuildGeometry();
    }

    private static void OnGeometryPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DynamicIslandNotch notch) notch.RebuildGeometry();
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DynamicIslandNotch notch)
        {
            notch._shapePath.Fill = notch.Fill;
            notch._shapePath.Stroke = notch.Stroke;
            notch._shapePath.StrokeThickness = notch.StrokeThickness;
        }
    }

    private void RebuildGeometry()
    {
        double w = ActualWidth;
        double h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        if (!IsNotchMode)
        {
            double r = Math.Min(NotchCornerRadius, Math.Min(w / 2.0, h / 2.0));
            _shapePath.Data = new RectangleGeometry
            {
                Rect = new Rect(0, 0, w, h)
            };
            // Rounded pill via PathGeometry when not notch mode
            var pillFig = new PathFigure { StartPoint = new Point(r, 0), IsClosed = true, IsFilled = true };
            pillFig.Segments.Add(new LineSegment { Point = new Point(w - r, 0) });
            pillFig.Segments.Add(new ArcSegment { Point = new Point(w, r), Size = new Size(r, r), SweepDirection = SweepDirection.Clockwise });
            pillFig.Segments.Add(new LineSegment { Point = new Point(w, h - r) });
            pillFig.Segments.Add(new ArcSegment { Point = new Point(w - r, h), Size = new Size(r, r), SweepDirection = SweepDirection.Clockwise });
            pillFig.Segments.Add(new LineSegment { Point = new Point(r, h) });
            pillFig.Segments.Add(new ArcSegment { Point = new Point(0, h - r), Size = new Size(r, r), SweepDirection = SweepDirection.Clockwise });
            pillFig.Segments.Add(new LineSegment { Point = new Point(0, r) });
            pillFig.Segments.Add(new ArcSegment { Point = new Point(r, 0), Size = new Size(r, r), SweepDirection = SweepDirection.Clockwise });
            var pillGeom = new PathGeometry();
            pillGeom.Figures.Add(pillFig);
            _shapePath.Data = pillGeom;
            return;
        }

        double f = Math.Max(0, EarFillet);
        double rBottom = Math.Max(0, NotchCornerRadius);
        f = Math.Min(f, w / 4.0);
        rBottom = Math.Min(rBottom, Math.Min(h, (w - 2.0 * f) / 2.0));

        var fig = new PathFigure
        {
            StartPoint = new Point(0, 0),
            IsFilled = true,
            IsClosed = true
        };

        if (f > 0.5)
        {
            fig.Segments.Add(new ArcSegment
            {
                Point = new Point(f, f),
                Size = new Size(f, f),
                SweepDirection = SweepDirection.Clockwise
            });
        }

        fig.Segments.Add(new LineSegment { Point = new Point(f, h - rBottom) });

        if (rBottom > 0.5)
        {
            fig.Segments.Add(new ArcSegment
            {
                Point = new Point(f + rBottom, h),
                Size = new Size(rBottom, rBottom),
                SweepDirection = SweepDirection.Counterclockwise
            });
        }

        fig.Segments.Add(new LineSegment { Point = new Point(w - f - rBottom, h) });

        if (rBottom > 0.5)
        {
            fig.Segments.Add(new ArcSegment
            {
                Point = new Point(w - f, h - rBottom),
                Size = new Size(rBottom, rBottom),
                SweepDirection = SweepDirection.Counterclockwise
            });
        }

        fig.Segments.Add(new LineSegment { Point = new Point(w - f, f) });

        if (f > 0.5)
        {
            fig.Segments.Add(new ArcSegment
            {
                Point = new Point(w, 0),
                Size = new Size(f, f),
                SweepDirection = SweepDirection.Clockwise
            });
        }

        var geom = new PathGeometry();
        geom.Figures.Add(fig);
        _shapePath.Data = geom;
    }
}
