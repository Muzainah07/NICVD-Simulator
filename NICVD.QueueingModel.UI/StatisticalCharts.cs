using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using QueueingModel;

namespace NICVD.QueueingModel.UI;

internal sealed class DistributionFrequencyPanel : UserControl
{
    private readonly ComboBox _distribution = new()
    {
        Dock = DockStyle.Top,
        DropDownStyle = ComboBoxStyle.DropDownList,
        Height = 30,
        Font = new Font("Segoe UI", 9.5f)
    };
    private readonly FrequencyChartControl _chart = new() { Dock = DockStyle.Fill };
    private VariableAnalysis? _analysis;

    public DistributionFrequencyPanel()
    {
        BackColor = Color.White;
        Padding = new Padding(0, 0, 0, 4);
        Controls.Add(_chart);
        Controls.Add(_distribution);
        _distribution.SelectedIndexChanged += (_, _) => UpdateChart();
    }

    public void SetAnalysis(VariableAnalysis analysis)
    {
        _analysis = analysis;
        string? selected = _distribution.SelectedItem as string;
        string? preferred = analysis.Accepted?.Distribution.Name
            ?? analysis.Closest?.Distribution.Name
            ?? analysis.Fits.FirstOrDefault()?.Distribution.Name;

        _distribution.BeginUpdate();
        _distribution.Items.Clear();
        foreach (FitResult fit in analysis.Fits)
            _distribution.Items.Add(fit.Distribution.Name);
        _distribution.EndUpdate();

        _distribution.Enabled = analysis.Fits.Count > 0;
        _distribution.SelectedItem = analysis.Fits.Any(f => f.Distribution.Name == selected)
            ? selected
            : preferred;
        UpdateChart();
    }

    private void UpdateChart()
    {
        FitResult? fit = _analysis?.Fits.FirstOrDefault(
            candidate => candidate.Distribution.Name == _distribution.SelectedItem as string);
        _chart.SetFit(_analysis?.Label ?? "Frequency", fit);
    }
}

internal sealed class FrequencyChartControl : Control
{
    private static readonly Color Navy = Color.FromArgb(17, 39, 68);
    private static readonly Color Teal = Color.FromArgb(15, 139, 141);
    private static readonly Color ExpectedColor = Color.FromArgb(83, 113, 145);
    private static readonly Color Muted = Color.FromArgb(104, 119, 137);
    private static readonly Color Grid = Color.FromArgb(224, 231, 238);
    private readonly ToolTip _toolTip = new();
    private readonly List<(RectangleF Bounds, string Text)> _barHits = new();
    private IReadOnlyList<FitBin> _bins = Array.Empty<FitBin>();
    private string _variable = "Frequency";
    private string? _distribution;

    public FrequencyChartControl()
    {
        BackColor = Color.White;
        DoubleBuffered = true;
        MinimumSize = new Size(240, 200);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void SetFit(string variable, FitResult? fit)
    {
        _variable = variable;
        _distribution = fit?.Distribution.Name;
        _bins = fit?.Bins ?? Array.Empty<FitBin>();
        _barHits.Clear();
        _toolTip.SetToolTip(this, string.Empty);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(BackColor);

        if (_bins.Count == 0)
        {
            string message = _distribution == null
                ? "No distribution fit is available for this dataset."
                : "No frequency bins are available.";
            DrawCentered(g, message, ClientRectangle);
            return;
        }

        const int left = 54;
        const int rightMargin = 12;
        const int top = 43;
        const int bottomMargin = 82;
        int right = Math.Max(left + 1, Width - rightMargin);
        int bottom = Math.Max(top + 1, Height - bottomMargin);
        int plotWidth = right - left;
        int plotHeight = bottom - top;
        double maximum = _bins.Max(bin => Math.Max(
            SafeCount(bin.Observed), SafeCount(bin.Expected)));
        maximum = maximum > 0 ? maximum * 1.12 : 1;

        using var axisPen = new Pen(Grid);
        using var axisText = new SolidBrush(Navy);
        using var mutedText = new SolidBrush(Muted);
        using var observedBrush = new SolidBrush(Teal);
        using var expectedBrush = new SolidBrush(ExpectedColor);
        using var titleFont = new Font(Font.FontFamily, 9.5f, FontStyle.Bold);
        using var smallFont = new Font(Font.FontFamily, 7.5f);
        using var labelFont = new Font(Font.FontFamily, 7.5f);

        g.DrawString($"{_variable} — observed vs expected ({_distribution})", titleFont, axisText, left, 5);
        DrawLegendItem(g, left, 25, "Observed", Teal, smallFont);
        DrawLegendItem(g, left + 100, 25, "Expected", ExpectedColor, smallFont);

        for (int tick = 0; tick <= 4; tick++)
        {
            float y = bottom - plotHeight * tick / 4f;
            double value = maximum * tick / 4.0;
            g.DrawLine(axisPen, left, y, right, y);
            g.DrawString(value.ToString("0.##", CultureInfo.InvariantCulture), smallFont, mutedText,
                2, y - smallFont.Height / 2f);
        }

        g.DrawLine(Pens.Gray, left, top, left, bottom);
        g.DrawLine(Pens.Gray, left, bottom, right, bottom);
        DrawRotatedLabel(g, "Frequency / count", 12, top + plotHeight / 2, -90, smallFont, axisText);
        DrawCentered(g, "Analysis bins / intervals", new Rectangle(left, Height - 19, plotWidth, 16), smallFont, axisText);

        _barHits.Clear();
        float slotWidth = (float)plotWidth / _bins.Count;
        float groupWidth = Math.Min(32, slotWidth * 0.76f);
        float barWidth = Math.Max(1, groupWidth / 2f - 1);
        for (int i = 0; i < _bins.Count; i++)
        {
            FitBin bin = _bins[i];
            float center = left + (i + 0.5f) * slotWidth;
            float observed = (float)(SafeCount(bin.Observed) / maximum * plotHeight);
            float expected = (float)(SafeCount(bin.Expected) / maximum * plotHeight);
            var observedRect = new RectangleF(
                center - groupWidth / 2f, bottom - observed, barWidth, observed);
            var expectedRect = new RectangleF(
                center + 1, bottom - expected, barWidth, expected);

            g.FillRectangle(observedBrush, observedRect);
            g.FillRectangle(expectedBrush, expectedRect);

            string label = ShortBinLabel(bin);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };
            g.DrawString(label, labelFont, axisText,
                new RectangleF(center - slotWidth / 2f, bottom + 4, slotWidth, 34), format);

            string detail = $"Bin: {FullBinLabel(bin)}{Environment.NewLine}" +
                            $"Observed: {bin.Observed.ToString(CultureInfo.InvariantCulture)}{Environment.NewLine}" +
                            $"Expected: {bin.Expected.ToString("F4", CultureInfo.InvariantCulture)}{Environment.NewLine}" +
                            $"Distribution: {_distribution}";
            _barHits.Add((InflateForHitTest(observedRect, slotWidth), detail));
            _barHits.Add((InflateForHitTest(expectedRect, slotWidth), detail));
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        string? text = _barHits.LastOrDefault(hit => hit.Bounds.Contains(e.Location)).Text;
        _toolTip.SetToolTip(this, text ?? string.Empty);
    }

    private static double SafeCount(double value) =>
        double.IsFinite(value) && value > 0 ? value : 0;

    private static RectangleF InflateForHitTest(RectangleF rectangle, float slotWidth)
    {
        if (rectangle.Height < 3)
            rectangle.Height = 3;
        if (rectangle.Width < 4)
            rectangle.Width = 4;
        rectangle.Inflate(Math.Max(0, (slotWidth - rectangle.Width) / 4), 0);
        return rectangle;
    }

    private static string ShortBinLabel(FitBin bin) =>
        $"{ShortBound(bin.Lower)}–{ShortBound(bin.Upper)}";

    private static string FullBinLabel(FitBin bin) =>
        $"{FullBound(bin.Lower)} – {FullBound(bin.Upper)}";

    private static string ShortBound(double value) =>
        double.IsNegativeInfinity(value) ? "−∞" :
        double.IsPositiveInfinity(value) ? "+∞" :
        value.ToString("0.##", CultureInfo.InvariantCulture);

    private static string FullBound(double value) =>
        double.IsNegativeInfinity(value) ? "−∞" :
        double.IsPositiveInfinity(value) ? "+∞" :
        value.ToString("F4", CultureInfo.InvariantCulture);

    private static void DrawLegendItem(Graphics g, int x, int y, string label, Color color, Font font)
    {
        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, x, y + 2, 12, 10);
        g.DrawString(label, font, Brushes.DimGray, x + 17, y);
    }

    private static void DrawRotatedLabel(Graphics g, string text, float x, float y, float angle, Font font, Brush brush)
    {
        GraphicsState state = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(angle);
        SizeF size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, -size.Width / 2, -size.Height / 2);
        g.Restore(state);
    }

    private static void DrawCentered(Graphics g, string text, Rectangle bounds, Font? font = null, Brush? brush = null)
    {
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        g.DrawString(text, font ?? SystemFonts.DefaultFont, brush ?? Brushes.Gray, bounds, format);
    }
}

internal sealed class QueueMetricsChartControl : Control
{
    private static readonly Color Navy = Color.FromArgb(17, 39, 68);
    private static readonly Color Teal = Color.FromArgb(15, 139, 141);
    private static readonly Color Blue = Color.FromArgb(83, 113, 145);
    private static readonly Color Grid = Color.FromArgb(224, 231, 238);
    private readonly ToolTip _toolTip = new();
    private readonly List<(RectangleF Bounds, string Text)> _barHits = new();
    private QueueMetrics? _metrics;

    public QueueMetricsChartControl()
    {
        BackColor = Color.White;
        DoubleBuffered = true;
        MinimumSize = new Size(300, 180);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void SetMetrics(QueueMetrics? metrics)
    {
        _metrics = metrics;
        _barHits.Clear();
        _toolTip.SetToolTip(this, string.Empty);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        _barHits.Clear();

        if (_metrics == null)
        {
            DrawCentered(g, "Queue metrics are unavailable for an unstable system.", ClientRectangle, Font, Brushes.Gray);
            return;
        }

        int sectionWidth = Math.Max(1, Width / 3);
        DrawPairChart(g, new Rectangle(0, 0, sectionWidth, Height), "Probability", "Utilization", _metrics.Rho, "Idle probability", _metrics.IdleProbability, 1, "");
        DrawPairChart(g, new Rectangle(sectionWidth, 0, sectionWidth, Height), "Customers", "Average queue (Lq)", _metrics.Lq, "In system (L)", _metrics.L, null, " customers");
        DrawPairChart(g, new Rectangle(sectionWidth * 2, 0, Width - sectionWidth * 2, Height), "Minutes", "Queue wait (Wq)", _metrics.Wq, "System time (W)", _metrics.W, null, " min");
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        string? text = _barHits.LastOrDefault(hit => hit.Bounds.Contains(e.Location)).Text;
        _toolTip.SetToolTip(this, text ?? string.Empty);
    }

    private void DrawPairChart(
        Graphics g,
        Rectangle bounds,
        string heading,
        string firstName,
        double firstValue,
        string secondName,
        double secondValue,
        double? fixedMaximum,
        string unit)
    {
        using var titleFont = new Font(Font.FontFamily, 9, FontStyle.Bold);
        using var labelFont = new Font(Font.FontFamily, 7.5f);
        using var valueFont = new Font(Font.FontFamily, 8, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Navy);
        using var gridPen = new Pen(Grid);
        using var firstBrush = new SolidBrush(Teal);
        using var secondBrush = new SolidBrush(Blue);

        int left = bounds.Left + 42;
        int right = Math.Max(left + 1, bounds.Right - 12);
        int top = bounds.Top + 35;
        int bottom = Math.Max(top + 1, bounds.Bottom - 54);
        int plotHeight = bottom - top;
        double max = fixedMaximum ?? Math.Max(firstValue, secondValue);
        max = double.IsFinite(max) && max > 0 ? max * 1.15 : 1;

        DrawCentered(g, heading, new Rectangle(bounds.Left + 8, bounds.Top + 3, bounds.Width - 16, 24), titleFont, titleBrush);
        for (int tick = 0; tick <= 2; tick++)
        {
            float y = bottom - plotHeight * tick / 2f;
            g.DrawLine(gridPen, left, y, right, y);
            g.DrawString((max * tick / 2.0).ToString("0.##", CultureInfo.InvariantCulture), labelFont, Brushes.DimGray,
                bounds.Left + 1, y - labelFont.Height / 2f);
        }

        g.DrawLine(Pens.Gray, left, top, left, bottom);
        g.DrawLine(Pens.Gray, left, bottom, right, bottom);
        float slot = (right - left) / 2f;
        float barWidth = Math.Min(50, slot * 0.52f);
        double safeFirst = SafeValue(firstValue);
        double safeSecond = SafeValue(secondValue);
        float firstHeight = (float)(safeFirst / max * plotHeight);
        float secondHeight = (float)(safeSecond / max * plotHeight);
        var firstRect = new RectangleF(left + slot * 0.5f - barWidth / 2, bottom - firstHeight, barWidth, firstHeight);
        var secondRect = new RectangleF(left + slot * 1.5f - barWidth / 2, bottom - secondHeight, barWidth, secondHeight);
        g.FillRectangle(firstBrush, firstRect);
        g.FillRectangle(secondBrush, secondRect);

        DrawCentered(g, DisplayValue(firstValue, unit), new Rectangle((int)firstRect.Left - 15, top, (int)barWidth + 30, 18), valueFont, titleBrush);
        DrawCentered(g, DisplayValue(secondValue, unit), new Rectangle((int)secondRect.Left - 15, top, (int)barWidth + 30, 18), valueFont, titleBrush);
        DrawCentered(g, firstName, new Rectangle((int)(left + slot * 0.05f), bottom + 5, (int)(slot * 0.9f), 38), labelFont, titleBrush);
        DrawCentered(g, secondName, new Rectangle((int)(left + slot * 1.05f), bottom + 5, (int)(slot * 0.9f), 38), labelFont, titleBrush);

        _barHits.Add((Inflate(firstRect), $"{firstName}: {firstValue.ToString("F6", CultureInfo.InvariantCulture)}{unit}"));
        _barHits.Add((Inflate(secondRect), $"{secondName}: {secondValue.ToString("F6", CultureInfo.InvariantCulture)}{unit}"));
    }

    private static double SafeValue(double value) =>
        double.IsFinite(value) && value > 0 ? value : 0;

    private static string DisplayValue(double value, string unit) =>
        double.IsFinite(value) ? value.ToString("0.###", CultureInfo.InvariantCulture) + unit : "—";

    private static RectangleF Inflate(RectangleF bounds)
    {
        if (bounds.Height < 3)
            bounds.Height = 3;
        bounds.Inflate(4, 0);
        return bounds;
    }

    private static void DrawCentered(Graphics g, string text, Rectangle bounds, Font font, Brush brush)
    {
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        g.DrawString(text, font, brush, bounds, format);
    }
}
