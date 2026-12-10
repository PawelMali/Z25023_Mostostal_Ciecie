using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Z25023_Mostostal_Cięcie.UI;

public partial class RangeGaugeControl : UserControl
{
    private const double Left = 16;
    private const double TrackWidth = 328;

    public RangeGaugeControl()
    {
        InitializeComponent();
    }

    public void Render(double scaleMaximum, double? minimum, double value, double maximum, string valueLabel = "Średnia", string format = "0.##")
    {
        GaugeCanvas.Children.Clear();

        if (scaleMaximum <= 0)
            return;

        double GetX(double v) => Left + Math.Clamp(v / scaleMaximum, 0, 1) * TrackWidth;

        double minX = GetX(minimum ?? 0);
        double maxX = GetX(maximum);
        double valueX = GetX(value);

        // Tło i zakres wskaźnika.
        AddRectangle(Left, 45, TrackWidth, 14, Brushes.Gainsboro);
        AddRectangle(minX, 45, Math.Max(0, maxX - minX), 14, Brushes.LightSteelBlue);

        // Znaczniki minimum i maksimum.
        if (minimum.HasValue)
            AddMarker(minX, 40, 65, Brushes.DimGray, 1.5);

        AddMarker(maxX, 40, 65, Brushes.DimGray, 1.5);

        // Znacznik wartości głównej.
        AddMarker(valueX, 36, 71, Brushes.DarkBlue, 3);

        // Pozycje opisów minimum i maksimum.
        double minLabelX = Math.Clamp(minX, 45, GaugeCanvas.Width - 45);
        double maxLabelX = Math.Clamp(maxX, 45, GaugeCanvas.Width - 45);

        // Zabezpieczenie przed nakładaniem się opisów.
        if (minimum.HasValue && maxLabelX - minLabelX < 100)
        {
            double center = (minLabelX + maxLabelX) / 2;

            minLabelX = Math.Clamp(center - 50, 45, GaugeCanvas.Width - 145);
            maxLabelX = minLabelX + 100;
        }

        if (minimum.HasValue)
        {
            AddText("Minimum", minLabelX, 0, Brushes.Gray, 11);
            AddText(minimum.Value.ToString(format), minLabelX, 14, Brushes.Black, 19, true);
        }

        AddText("Maksimum", maxLabelX, 0, Brushes.Gray, 11);
        AddText(maximum.ToString(format), maxLabelX, 14, Brushes.Black, 19, true);

        // Podziałka.
        for (int i = 0; i <= 4; i++)
        {
            double tick = scaleMaximum * i / 4;
            double x = GetX(tick);

            AddMarker(x, 69, 73, Brushes.Gray, 1);
            AddText(tick.ToString("0.#"), x, 75, Brushes.Gray, 10);
        }

        // Wartość główna pod wskaźnikiem.
        AddText(valueLabel, valueX, 88, Brushes.DarkBlue, 11);
        AddText(value.ToString(format), valueX, 100, Brushes.DarkBlue, 23, true);
    }

    private void AddRectangle(double x, double y, double width, double height, Brush brush)
    {
        var rectangle = new Rectangle { Width = width, Height = height, Fill = brush, RadiusX = 3, RadiusY = 3 };

        Canvas.SetLeft(rectangle, x);
        Canvas.SetTop(rectangle, y);
        GaugeCanvas.Children.Add(rectangle);
    }

    private void AddMarker(double x, double top, double bottom, Brush brush, double thickness)
    {
        GaugeCanvas.Children.Add(new Line
        {
            X1 = x,
            X2 = x,
            Y1 = top,
            Y2 = bottom,
            Stroke = brush,
            StrokeThickness = thickness
        });
    }

    private void AddText(string text, double x, double y, Brush brush, double fontSize = 11, bool bold = false)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            Foreground = brush,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
        };

        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        double left = Math.Clamp(x - label.DesiredSize.Width / 2, 0, Math.Max(0, GaugeCanvas.Width - label.DesiredSize.Width));

        Canvas.SetLeft(label, left);
        Canvas.SetTop(label, y);
        GaugeCanvas.Children.Add(label);
    }
}
