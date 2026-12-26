using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AlbionRadar;

public partial class MainWindow : Window
{
    private sealed record RadarMarker(double X, double Y, string Type);
    private readonly List<RadarMarker> _markers = new();
    private double _zoom = 1.0;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => DrawRadar();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void RadarCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => DrawRadar();

    private void ZoomSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _zoom = e.NewValue;
        if (IsLoaded) DrawRadar();
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (IsLoaded) Opacity = e.NewValue;
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        _markers.Clear();
        DrawRadar();
    }

    private void RadarCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var p = e.GetPosition(RadarCanvas);
        double w = RadarCanvas.ActualWidth;
        double h = RadarCanvas.ActualHeight;
        if (w <= 0 || h <= 0) return;

        double dx = (p.X - w / 2) / w;
        double dy = (p.Y - h / 2) / h;

        if (Math.Sqrt(dx * dx + dy * dy) > 0.48) return;

        string type = (MarkerTypeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Player";
        _markers.Add(new RadarMarker(dx, dy, type));
        DrawRadar();
    }

    private void RadarCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_markers.Count == 0) return;

        var p = e.GetPosition(RadarCanvas);
        double w = RadarCanvas.ActualWidth;
        double h = RadarCanvas.ActualHeight;

        var nearest = _markers
            .Select(m => new
            {
                Marker = m,
                Distance = Math.Pow(w / 2 + m.X * w - p.X, 2) +
                           Math.Pow(h / 2 + m.Y * h - p.Y, 2)
            })
            .OrderBy(x => x.Distance)
            .First();

        if (nearest.Distance < 30 * 30)
        {
            _markers.Remove(nearest.Marker);
            DrawRadar();
        }
    }

    private void DrawRadar()
    {
        if (RadarCanvas is null) return;

        RadarCanvas.Children.Clear();
        double w = RadarCanvas.ActualWidth;
        double h = RadarCanvas.ActualHeight;
        if (w < 10 || h < 10) return;

        // Grid
        double spacing = 50 * _zoom;
        for (double x = w / 2 % spacing; x < w; x += spacing)
            AddLine(x, 0, x, h, Color.FromArgb(65, 145, 160, 175), 1);
        for (double y = h / 2 % spacing; y < h; y += spacing)
            AddLine(0, y, w, y, Color.FromArgb(65, 145, 160, 175), 1);

        // Subtle range rings
        double radius = Math.Min(w, h) * 0.46;
        foreach (double factor in new[] { 0.33, 0.66, 1.0 })
        {
            var ring = new Ellipse
            {
                Width = radius * 2 * factor,
                Height = radius * 2 * factor,
                Stroke = new SolidColorBrush(Color.FromArgb(85, 130, 150, 170)),
                StrokeThickness = 1,
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(ring, w / 2 - ring.Width / 2);
            Canvas.SetTop(ring, h / 2 - ring.Height / 2);
            RadarCanvas.Children.Add(ring);
        }

        // Player position and facing indicator (visual reference only)
        AddLine(w / 2, h / 2, w / 2, h / 2 - 25, Color.FromRgb(72, 166, 255), 2);
        AddDot(w / 2, h / 2, 7, Color.FromRgb(72, 166, 255), true);

        foreach (var marker in _markers)
        {
            Color color = marker.Type switch
            {
                "Player" => Color.FromRgb(255, 75, 75),
                "Mob" => Color.FromRgb(69, 219, 118),
                _ => Color.FromRgb(255, 211, 71)
            };

            double x = w / 2 + marker.X * w;
            double y = h / 2 + marker.Y * h;
            AddDot(x, y, 6, color, true);
        }
    }

    private void AddLine(double x1, double y1, double x2, double y2, Color color, double thickness)
    {
        RadarCanvas.Children.Add(new Line
        {
            X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
            Stroke = new SolidColorBrush(color),
            StrokeThickness = thickness
        });
    }

    private void AddDot(double x, double y, double radius, Color color, bool filled)
    {
        var dot = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Fill = filled ? new SolidColorBrush(color) : Brushes.Transparent,
            Stroke = new SolidColorBrush(color),
            StrokeThickness = 1.5
        };
        Canvas.SetLeft(dot, x - radius);
        Canvas.SetTop(dot, y - radius);
        RadarCanvas.Children.Add(dot);
    }
}
