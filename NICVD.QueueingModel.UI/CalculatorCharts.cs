using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace NICVD.QueueingModel.UI;

internal sealed class SampleHistogramControl : Control
{
    private readonly ToolTip _toolTip = new();
    private readonly List<(RectangleF Bounds, string Text)> _hits = new();
    private IReadOnlyList<double> _values = Array.Empty<double>();
    private string _title = "Observed frequency";

    public SampleHistogramControl()
    {
        BackColor = Color.White;
        DoubleBuffered = true;
        MinimumSize = new Size(280, 210);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void SetData(string title, IReadOnlyList<double> values)
    {
        _title = title;
        _values = values.Where(double.IsFinite).ToArray();
        _hits.Clear();
        _toolTip.SetToolTip(this, string.Empty);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        _hits.Clear();
        if (_values.Count == 0)
        {
            DrawCentered(g, "No customer samples are available.", ClientRectangle, Brushes.Gray);
            return;
        }

        const int left = 54, top = 40, bottomMargin = 48, rightMargin = 14;
        int right = Math.Max(left + 1, Width - rightMargin);
        int bottom = Math.Max(top + 1, Height - bottomMargin);
        int plotWidth = right - left, plotHeight = bottom - top;
        double minimum = _values.Min(), maximum = _values.Max();
        int bins = Math.Clamp((int)Math.Ceiling(Math.Sqrt(_values.Count)), 1, 24);
        double range = maximum - minimum;
        double binWidth = range > 0 ? range / bins : 1;
        var counts = new int[bins];
        foreach (double value in _values)
        {
            int index = range > 0 ? (int)((value - minimum) / binWidth) : 0;
            counts[Math.Min(bins - 1, Math.Max(0, index))]++;
        }

        using var grid = new Pen(Color.FromArgb(224, 231, 238));
        using var navy = new SolidBrush(Color.FromArgb(17, 39, 68));
        using var teal = new SolidBrush(Color.FromArgb(15, 139, 141));
        using var titleFont = new Font(Font.FontFamily, 9.5f, FontStyle.Bold);
        using var smallFont = new Font(Font.FontFamily, 7.5f);
        g.DrawString(_title, titleFont, navy, left, 7);
        int maxCount = Math.Max(1, counts.Max());
        for (int tick = 0; tick <= 4; tick++)
        {
            float y = bottom - plotHeight * tick / 4f;
            g.DrawLine(grid, left, y, right, y);
            g.DrawString((maxCount * tick / 4.0).ToString("0.#", CultureInfo.InvariantCulture),
                smallFont, Brushes.DimGray, 3, y - smallFont.Height / 2f);
        }

        g.DrawLine(Pens.Gray, left, top, left, bottom);
        g.DrawLine(Pens.Gray, left, bottom, right, bottom);
        float slot = (float)plotWidth / bins;
        float barWidth = Math.Max(1, slot * 0.72f);
        for (int i = 0; i < bins; i++)
        {
            float height = (float)counts[i] / maxCount * plotHeight;
            var rect = new RectangleF(left + i * slot + (slot - barWidth) / 2, bottom - height, barWidth, height);
            g.FillRectangle(teal, rect);
            if (i == 0 || i == bins - 1 || i == bins / 2)
            {
                double lower = minimum + i * binWidth;
                string label = range > 0 ? lower.ToString("0.##", CultureInfo.InvariantCulture) : minimum.ToString("0.##", CultureInfo.InvariantCulture);
                DrawCentered(g, label, new Rectangle((int)(left + i * slot - 10), bottom + 4, (int)slot + 20, 18), Brushes.DimGray);
            }
            string upper = (minimum + (i + 1) * binWidth).ToString("0.####", CultureInfo.InvariantCulture);
            _hits.Add((rect, $"{_title}{Environment.NewLine}Count: {counts[i]}{Environment.NewLine}Bin upper bound: {upper}"));
        }

        DrawCentered(g, "Time (minutes)", new Rectangle(left, Height - 20, plotWidth, 16), Brushes.DimGray);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _toolTip.SetToolTip(this, _hits.LastOrDefault(hit => hit.Bounds.Contains(e.Location)).Text ?? string.Empty);
    }

    private static void DrawCentered(Graphics g, string text, Rectangle bounds, Brush brush)
    {
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, SystemFonts.DefaultFont, brush, bounds, format);
    }
}
