using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Z25023_Mostostal_Cięcie.Core;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Z25023_Mostostal_Cięcie.UI;

public partial class ToolLoadVisualizerControl : UserControl
{
    public ToolLoadVisualizerControl()
    {
        InitializeComponent();
    }

    public void Clear()
    {
        StepsPanel.Children.Clear();
        ForceStatsPanel.Visibility = Visibility.Collapsed;
        MomentStatsPanel.Visibility = Visibility.Collapsed;
        ModuleStatsPanel.Visibility = Visibility.Collapsed;

        ForceCanvas.Children.Clear();
        MomentCanvas.Children.Clear();
        ModuleCanvas.Children.Clear();
    }

    public void RenderPeriod(IReadOnlyList<SimulationStep> steps, MachineConfig machine)
    {
        Clear();

        var analyzer = new ToolLoadAnalyzer(machine);
        var period = analyzer.AnalyzePeriod(steps);

        // Wizualizacja poszczególnych taktów.
        for (int i = 0; i < steps.Count; i++)
        {
            var control = new ToolLoadStepControl();
            control.RenderStep(i + 1, steps[i], period.Cycles[i], machine);
            StepsPanel.Children.Add(control);
        }

        // Statystyka siły nacisku.
        CycleCountText.Text = period.CycleCount.ToString();
        TotalPunchesText.Text = period.TotalPunches.ToString();

        ForceGauge.Render(machine.MaxPunches, period.MinForce, period.MeanForce, period.MaxForce, format: "F2");

        ForceStdDevText.Text = period.ForceStdDev.ToString("F2");
        ForceCVText.Text = period.ForceCV.ToString("P2");
        SinglePunchCyclesText.Text = period.SinglePunchCycles.ToString();

        ForceStatsPanel.Visibility = Visibility.Visible;

        // Statystyka momentu mimośrodowego.
        double momentScale = GetMomentScaleMaximum(machine);

        double maxPunchPosition = Enumerable.Range(0, machine.MaxPunches).Max(i => Math.Abs(machine.GetPhysicalPunchPosition(i)));
        double eccentricityScale = Math.Max(100, Math.Ceiling(maxPunchPosition / 100) * 100);

        MomentGauge.Render(momentScale, null, period.RmsMoment, period.MaxAbsMoment, "RMS momentu", "F2");

        EccentricityGauge.Render(eccentricityScale, null, period.MeanAbsEccentricity, period.MaxAbsEccentricity, "Średni mimośród", "F2");

        MomentStatsPanel.Visibility = Visibility.Visible;

        // Statystyka obciążenia modułów.
        ModuleImbalanceGauge.Render(64, null, period.MeanModuleImbalance, period.MaxModuleImbalance, "Średnia", "F2");

        RelativeImbalanceText.Text = period.MeanRelativeModuleImbalance.ToString("P2");
        RelativeImbalanceBar.Value = period.MeanRelativeModuleImbalance;

        ModuleStatsPanel.Visibility = Visibility.Visible;

        RenderForceChart(period, machine);
        RenderMomentChart(period, machine);
        RenderModuleChart(period, machine);
    }

    private static void DrawRectangle(Canvas canvas, double x, double y, double width, double height, Brush brush)
    {
        var rectangle = new Rectangle { Width = width, Height = height, Fill = brush };

        Canvas.SetLeft(rectangle, x);
        Canvas.SetTop(rectangle, y);
        canvas.Children.Add(rectangle);
    }

    private static void DrawLine(Canvas canvas, double x1, double y1, double x2, double y2, Brush brush, bool dashed = false)
    {
        var line = new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = brush, StrokeThickness = 1 };

        if (dashed)
            line.StrokeDashArray = new DoubleCollection { 5, 3 };

        canvas.Children.Add(line);
    }

    private static void DrawText(Canvas canvas, string text, double x, double y, Brush brush, double fontSize = 12)
    {
        var label = new TextBlock { Text = text, Foreground = brush, FontSize = fontSize };

        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        Canvas.SetLeft(label, x - label.DesiredSize.Width / 2);
        Canvas.SetTop(label, y);
        canvas.Children.Add(label);
    }

    private void RenderForceChart(PeriodLoad period, MachineConfig machine)
    {
        ForceCanvas.Children.Clear();

        const double left = 40;
        const double top = 20;
        const double bottom = 205;
        const double width = 550;

        double height = bottom - top;
        double scale = height / machine.MaxPunches;
        double slotWidth = width / period.CycleCount;
        double barWidth = slotWidth * 0.65;

        // Siatka pozioma.
        for (int force = 0; force <= machine.MaxPunches; force += 8)
        {
            double y = bottom - force * scale;

            DrawLine(ForceCanvas, left, y, left + width, y, Brushes.LightGray);
            DrawText(ForceCanvas, force.ToString(), 20, y - 8, Brushes.Gray);
        }

        // Słupki skumulowane STD + SER.
        for (int i = 0; i < period.CycleCount; i++)
        {
            var cycle = period.Cycles[i];

            double x = left + i * slotWidth + (slotWidth - barWidth) / 2;
            double standardHeight = cycle.StandardPunches * scale;
            double serrationHeight = cycle.SerrationPunches * scale;

            DrawRectangle(ForceCanvas, x, bottom - standardHeight, barWidth, standardHeight, Brushes.Red);

            DrawRectangle(ForceCanvas, x, bottom - standardHeight - serrationHeight, barWidth, serrationHeight, Brushes.LimeGreen);

            DrawText(ForceCanvas, cycle.TotalForce.ToString(), x + barWidth / 2, bottom - cycle.TotalForce * scale - 18, Brushes.Black);

            DrawText(ForceCanvas, (i + 1).ToString(), x + barWidth / 2, bottom + 5, Brushes.Gray);
        }

        // Średnie obciążenie okresu.
        double meanY = bottom - period.MeanForce * scale;

        DrawLine(ForceCanvas, left, meanY, left + width, meanY, Brushes.DarkBlue, true);
    }

    private void RenderMomentChart(PeriodLoad period, MachineConfig machine)
    {
        MomentCanvas.Children.Clear();

        const double left = 60;
        const double top = 20;
        const double bottom = 205;
        const double width = 530;

        double zeroY = (top + bottom) / 2;

        // Maksymalne teoretyczne momenty wynikające z geometrii narzędzia.
        var positions = Enumerable.Range(0, machine.MaxPunches)
            .Select(machine.GetPhysicalPunchPosition).ToList();

        double negativeMoment = Math.Abs(positions.Where(x => x < 0).Sum());
        double positiveMoment = positions.Where(x => x > 0).Sum();

        double maxMoment = GetMomentScaleMaximum(machine);

        // Zaokrąglenie skali do pełnego 1000.
        maxMoment = Math.Max(1000, Math.Ceiling(maxMoment / 1000) * 1000);

        double scale = (bottom - top) / (2 * maxMoment);
        double slotWidth = width / period.CycleCount;
        double barWidth = slotWidth * 0.65;

        // Siatka pozioma.
        for (int i = -2; i <= 2; i++)
        {
            double value = i * maxMoment / 2;
            double y = zeroY - value * scale;

            DrawLine(MomentCanvas, left, y, left + width, y, i == 0 ? Brushes.Black : Brushes.LightGray);
            DrawText(MomentCanvas, value.ToString("F0"), 30, y - 8, Brushes.Gray);
        }

        // Momenty kolejnych taktów.
        for (int i = 0; i < period.CycleCount; i++)
        {
            double moment = period.Cycles[i].Moment;

            double x = left + i * slotWidth + (slotWidth - barWidth) / 2;
            double barHeight = Math.Abs(moment) * scale;
            double y = moment >= 0 ? zeroY - barHeight : zeroY;

            Brush color = moment >= 0 ? Brushes.DarkBlue : Brushes.SteelBlue;

            DrawRectangle(MomentCanvas, x, y, barWidth, barHeight, color);
            DrawText(MomentCanvas, (i + 1).ToString(), x + barWidth / 2, bottom + 5, Brushes.Gray);

            double labelY = moment >= 0 ? y - 16 : y + barHeight + 2;

            DrawText(MomentCanvas, moment.ToString("F0"), x + barWidth / 2, labelY, Brushes.Black, 10);
        }
    }

    private void RenderModuleChart(PeriodLoad period, MachineConfig machine)
    {
        ModuleCanvas.Children.Clear();

        const double left = 30;
        const double top = 33;
        const double bottom = 153;
        const double width = 320;

        int maxModuleLoad = period.CycleCount * 8;

        double scale = (bottom - top) / maxModuleLoad;
        double slotWidth = width / 4;
        double barWidth = 50;

        // Siatka pozioma.
        for (int i = 0; i <= 4; i++)
        {
            double value = maxModuleLoad * i / 4.0;
            double y = bottom - value * scale;

            DrawLine(ModuleCanvas, left, y, left + width, y, Brushes.LightGray);
            DrawText(ModuleCanvas, value.ToString("F0"), 15, y - 8, Brushes.Gray, 11);
        }

        // Obciążenie poszczególnych modułów.
        for (int module = 0; module < 4; module++)
        {
            int load = period.ModuleLoads[module];

            bool serration = machine.IsSerrationPunch(module * 8);

            Brush color = serration ? Brushes.LimeGreen : Brushes.Red;
            Brush textColor = serration ? Brushes.DarkGreen : Brushes.DarkRed;

            double x = left + module * slotWidth + (slotWidth - barWidth) / 2;
            double centerX = x + barWidth / 2;

            double barHeight = load * scale;
            double utilization = (double)load / maxModuleLoad;

            DrawRectangle(ModuleCanvas, x, top, barWidth, bottom - top, Brushes.WhiteSmoke);
            DrawRectangle(ModuleCanvas, x, bottom - barHeight, barWidth, barHeight, color);

            DrawText(ModuleCanvas, load.ToString(), centerX, bottom - barHeight - 22, Brushes.Black, 16);

            DrawText(ModuleCanvas, $"M{module + 1}", centerX, bottom + 5, Brushes.Black, 13);
            DrawText(ModuleCanvas, serration ? "SER" : "STD", centerX, bottom + 23, textColor, 11);
            DrawText(ModuleCanvas, utilization.ToString("P1"), centerX, bottom + 40, Brushes.Gray, 12);
        }
    }

    private static double GetMomentScaleMaximum(MachineConfig machine)
    {
        var positions = Enumerable.Range(0, machine.MaxPunches).Select(machine.GetPhysicalPunchPosition).ToList();

        double negativeMoment = Math.Abs(positions.Where(x => x < 0).Sum());
        double positiveMoment = positions.Where(x => x > 0).Sum();

        double maxMoment = Math.Max(negativeMoment, positiveMoment);

        return Math.Max(1000, Math.Ceiling(maxMoment / 1000) * 1000);
    }
}