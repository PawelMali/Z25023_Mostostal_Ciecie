using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.UI;

public partial class ToolLoadStepControl : UserControl
{
    private const double CenterX = 480;
    private const double AxisY = 90;
    private const double DrawingHalfWidth = 440;

    public ToolLoadStepControl()
    {
        InitializeComponent();
    }

    public void RenderStep(int cycleIndex, SimulationStep step, CycleLoad load, MachineConfig machine)
    {
        DrawingCanvas.Children.Clear();

        TitleTextBlock.Text = $"TAKT {cycleIndex} – {load.TotalForce} aktywnych stempli";
        LoadTextBlock.Text = $"STD: {load.StandardPunches} | SER: {load.SerrationPunches} | Moduły: {string.Join(" / ", load.ModuleLoads)} | Moment: {load.Moment:F2} j.s.·mm | Środek: {load.CenterOfForce:F2} mm | D: {load.ModuleImbalance:F2}";

        double maxPosition = Enumerable.Range(0, machine.MaxPunches).Max(i => Math.Abs(machine.GetPhysicalPunchPosition(i)));
        double scale = DrawingHalfWidth / maxPosition;

        double GetX(double position) => CenterX + position * scale;

        // Tło poszczególnych modułów.
        for (int module = 0; module < 4; module++)
        {
            double left = GetX(machine.GetNominalPunchPosition(module * 8) - machine.Pitch / 2);
            double right = GetX(machine.GetNominalPunchPosition(module * 8 + 7) + machine.Pitch / 2);

            AddRectangle(left, 18, right - left, 82, module % 2 == 0 ? Brushes.WhiteSmoke : Brushes.AliceBlue);
            AddText($"M{module + 1} ({load.ModuleLoads[module]})", (left + right) / 2, 0);
        }

        // Belka narzędzia.
        AddRectangle(10, AxisY - 5, 940, 10, Brushes.Silver);

        // Środek prasy.
        DrawingCanvas.Children.Add(new Line
        {
            X1 = CenterX,
            X2 = CenterX,
            Y1 = 18,
            Y2 = 100,
            Stroke = Brushes.Black,
            StrokeThickness = 1.5,
            StrokeDashArray = new DoubleCollection { 4, 3 }
        });

        AddText("0 mm", CenterX, 143);

        // Stemple.
        for (int i = 0; i < machine.MaxPunches; i++)
        {
            double position = machine.GetPhysicalPunchPosition(i);
            double x = GetX(position);

            bool active = (step.PunchesMask & (1u << i)) != 0;
            bool serration = machine.IsSerrationPunch(i);

            Brush color = serration ? Brushes.LimeGreen : Brushes.Red;
            Brush textColor = active
                ? (serration ? Brushes.DarkGreen : Brushes.DarkRed)
                : Brushes.Gray;

            // Numer stempla zgodny z maską PLC.
            AddText(i.ToString(), x, 24, textColor, 12);

            // Wizualizacja siły.
            if (active)
                DrawArrow(x, 44, AxisY - 7, color);
            else
                AddRectangle(x - 2, 55, 4, 25, Brushes.LightGray);

            // Indywidualny wkład stempla do momentu.
            double moment = active
                ? PositionMath.ToMillimeters(PositionMath.ToTicks(position))
                : 0;

            double labelY = i % 2 == 0 ? 105 : 122;

            AddText(moment.ToString("F2"), x, labelY, textColor, 11);
        }

        // Środek wypadkowej siły nacisku.
        if (load.CenterOfForce.HasValue)
        {
            var marker = new Ellipse
            {
                Width = 14,
                Height = 14,
                Fill = Brushes.Blue
            };

            Canvas.SetLeft(marker, GetX(load.CenterOfForce.Value) - 7);
            Canvas.SetTop(marker, AxisY - 7);
            DrawingCanvas.Children.Add(marker);
        }
    }

    private void DrawArrow(double x, double top, double bottom, Brush color)
    {
        DrawingCanvas.Children.Add(new Line
        {
            X1 = x,
            X2 = x,
            Y1 = top,
            Y2 = bottom,
            Stroke = color,
            StrokeThickness = 3
        });

        DrawingCanvas.Children.Add(new Polyline
        {
            Points = new PointCollection
            {
                new Point(x - 5, bottom - 8),
                new Point(x, bottom),
                new Point(x + 5, bottom - 8)
            },
            Stroke = color,
            StrokeThickness = 3
        });
    }

    private void AddRectangle(double x, double y, double width, double height, Brush color)
    {
        var rectangle = new Rectangle { Width = width, Height = height, Fill = color };

        Canvas.SetLeft(rectangle, x);
        Canvas.SetTop(rectangle, y);
        DrawingCanvas.Children.Add(rectangle);
    }

    private void AddText(string text, double x, double y, Brush? color = null, double fontSize = 11)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            Foreground = color ?? Brushes.DimGray
        };

        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        Canvas.SetLeft(label, x - label.DesiredSize.Width / 2);
        Canvas.SetTop(label, y);
        DrawingCanvas.Children.Add(label);
    }
}