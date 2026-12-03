using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using QueueSim.Logic;

namespace NICVD.QueueingModel.UI;

internal sealed class GanttChartViewport : Panel
{
    private const int MaximumChartWidth = 32760;
    private const int PixelsPerCustomer = 36;
    private readonly GanttChartControl _chart = new();
    private int _customerCount;
    private int _serverCount = 1;

    public GanttChartViewport()
    {
        AutoScroll = true;
        BackColor = Color.White;
        _chart.Location = Point.Empty;
        Controls.Add(_chart);
        SizeChanged += (_, _) => ResizeChart();
        ResizeChart();
    }

    public static int RequiredSectionHeight(int servers) =>
        Math.Max(290, RequiredChartHeight(servers) + 62);

    public void SetData(IReadOnlyList<Segment> segments, int servers, int end, int serverStart = 0, bool priority = false)
    {
        _customerCount = segments.Select(segment => segment.Id).Distinct().Count();
        _serverCount = Math.Max(1, servers);
        _chart.SetData(segments, servers, end, serverStart, priority);
        ResizeChart();
    }

    private void ResizeChart()
    {
        int widthForCustomers = (int)Math.Min(MaximumChartWidth, (long)_customerCount * PixelsPerCustomer);
        int width = Math.Max(ClientSize.Width, widthForCustomers);
        int height = RequiredChartHeight(_serverCount);
        _chart.Size = new Size(width, height);
        AutoScrollMinSize = _chart.Size;
    }

    private static int RequiredChartHeight(int servers) =>
        Math.Max(190, 70 + Math.Max(1, servers) * 30);
}

internal sealed class GanttChartControl : Control
{
    private static readonly Color IdleColor = Color.FromArgb(232, 237, 242);
    private static readonly Color[] PriorityColors =
    {
        Color.FromArgb(15, 139, 141), Color.FromArgb(59, 130, 246),
        Color.FromArgb(239, 68, 68), Color.FromArgb(245, 158, 11),
        Color.FromArgb(34, 197, 94), Color.FromArgb(139, 92, 246),
        Color.FromArgb(236, 72, 153), Color.FromArgb(14, 165, 233),
        Color.FromArgb(132, 204, 22), Color.FromArgb(249, 115, 22)
    };
    private readonly ToolTip _toolTip = new();
    private readonly List<(RectangleF Bounds, string Text)> _hits = new();
    private IReadOnlyList<Segment> _segments = Array.Empty<Segment>();
    private int _servers;
    private int _start;
    private int _end = 1;
    private bool _priority;

    public GanttChartControl()
    {
        DoubleBuffered = true;
        Height = 250;
        BackColor = Color.White;
        MinimumSize = new Size(600, 190);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void SetData(IReadOnlyList<Segment> segments, int servers, int end, int serverStart = 0, bool priority = false)
    {
        _segments = segments;
        _servers = servers;
        _start = Math.Max(0, serverStart);
        _end = Math.Max(Math.Max(1, end), _start + 1);
        _priority = priority;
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
        if (_servers <= 0)
        {
            DrawCentered(g, "Run a simulation to view the server timeline.", ClientRectangle, Brushes.Gray);
            return;
        }

        const int left = 78, rightMargin = 18, top = 38, bottomMargin = 32;
        int right = Math.Max(left + 1, Width - rightMargin);
        int plotWidth = right - left;
        int rowHeight = Math.Max(30, (Height - top - bottomMargin) / _servers);
        using var axis = new Pen(Color.FromArgb(205, 215, 225));
        using var label = new SolidBrush(Color.FromArgb(17, 39, 68));
        using var idle = new SolidBrush(IdleColor);
        using var idleBorder = new Pen(Color.FromArgb(190, 199, 209));
        using var textFont = new Font(Font.FontFamily, 8);

        g.DrawString("Service intervals (colored) · idle periods (gray)", textFont, label, left, 8);
        for (int server = 0; server < _servers; server++)
        {
            int y = top + server * rowHeight;
            g.DrawString($"Server {server + 1}", Font, label, 8, y + 5);
            g.DrawLine(axis, left, y + rowHeight - 3, right, y + rowHeight - 3);

            List<Segment> lane = _segments.Where(segment => segment.Server == server)
                .OrderBy(segment => segment.Start).ToList();
            int cursor = _start;
            foreach (Segment segment in lane)
            {
                if (segment.Start > cursor)
                    DrawIdle(g, idle, idleBorder, left, plotWidth, cursor, segment.Start, y, rowHeight);
                float x = left + (float)segment.Start / _end * plotWidth;
                float width = Math.Max(2, (float)(segment.End - segment.Start) / _end * plotWidth);
                var bounds = new RectangleF(x, y + 3, width, Math.Max(18, rowHeight - 9));
                using var bar = new SolidBrush(_priority && segment.Customer.Priority > 0
                    ? PriorityColors[(segment.Customer.Priority - 1) % PriorityColors.Length]
                    : PriorityColors[0]);
                g.FillRectangle(bar, bounds);
                bool resumed = segment.Start > segment.Customer.Start;
                using var outline = new Pen(resumed ? Color.FromArgb(17, 39, 68) : Color.White, resumed ? 1.5f : 1);
                if (resumed) outline.DashPattern = new[] { 3f, 2f };
                g.DrawRectangle(outline, bounds.X, bounds.Y, bounds.Width, bounds.Height);
                if (width > 24)
                    g.DrawString($"C{segment.Id}{(resumed ? "↻" : "")}", textFont, Brushes.White, bounds.X + 3, bounds.Y + 3);
                _hits.Add((bounds, $"Customer {segment.Id}{Environment.NewLine}Server {server + 1}{Environment.NewLine}" +
                    $"Service: {segment.Start}–{segment.End} min, {segment.End - segment.Start} min" +
                    (resumed ? $"{Environment.NewLine}Resumed after interruption" : "")));
                cursor = Math.Max(cursor, segment.End);
            }
            if (cursor < _end)
                DrawIdle(g, idle, idleBorder, left, plotWidth, cursor, _end, y, rowHeight);
        }

        g.DrawLine(axis, left, Height - bottomMargin, right, Height - bottomMargin);
        g.DrawString("0", Font, label, left, Height - bottomMargin + 4);
        g.DrawString($"{_end} min", Font, label, right - 45, Height - bottomMargin + 4);
        g.DrawString("Time", Font, label, Math.Max(left, (left + right) / 2 - 15), Height - 18);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = _hits.LastOrDefault(candidate => candidate.Bounds.Contains(e.Location));
        _toolTip.SetToolTip(this, hit.Text ?? string.Empty);
    }

    private void DrawIdle(Graphics g, Brush fill, Pen border, int left, int plotWidth,
        int start, int end, int y, int rowHeight)
    {
        float x = left + (float)start / _end * plotWidth;
        float width = Math.Max(1, (float)(end - start) / _end * plotWidth);
        var bounds = new RectangleF(x, y + 3, width, Math.Max(18, rowHeight - 9));
        g.FillRectangle(fill, bounds);
        g.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width, bounds.Height);
        if (width > 30)
            g.DrawString("Idle", Font, Brushes.DimGray, bounds.X + 3, bounds.Y + 3);
        _hits.Add((bounds, $"Server idle{Environment.NewLine}{start}–{end} min, {end - start} min"));
    }

    private static void DrawCentered(Graphics g, string text, Rectangle bounds, Brush brush)
    {
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, SystemFonts.DefaultFont, brush, bounds, format);
    }
}

internal sealed class QueueChartControl : Control
{
    private IReadOnlyList<int[]> _points = Array.Empty<int[]>();
    private int _maxTime = 1;
    private int _maxQueue = 1;

    public QueueChartControl()
    {
        DoubleBuffered = true;
        Height = 220;
        BackColor = Color.White;
        MinimumSize = new Size(600, 170);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void SetData(IReadOnlyList<int[]> points)
    {
        _points = points;
        _maxTime = Math.Max(1, points.Count == 0 ? 1 : points.Max(point => point[0]));
        _maxQueue = Math.Max(1, points.Count == 0 ? 1 : points.Max(point => point[1]));
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        if (_points.Count == 0)
        {
            g.DrawString("Queue-length data appears after a simulation run.", Font, Brushes.Gray, 12, 12);
            return;
        }

        const int left = 54, rightMargin = 18, top = 20, bottomMargin = 38;
        int right = Math.Max(left + 1, Width - rightMargin);
        int bottom = Math.Max(top + 1, Height - bottomMargin);
        int plotWidth = right - left, plotHeight = bottom - top;
        using var grid = new Pen(Color.FromArgb(224, 231, 238));
        using var line = new Pen(Color.FromArgb(15, 139, 141), 2.2f);
        using var text = new SolidBrush(Color.FromArgb(17, 39, 68));
        g.DrawLine(Pens.Gray, left, top, left, bottom);
        g.DrawLine(Pens.Gray, left, bottom, right, bottom);
        for (int tick = 0; tick <= 4; tick++)
        {
            float y = bottom - plotHeight * tick / 4f;
            g.DrawLine(grid, left, y, right, y);
            g.DrawString((_maxQueue * tick / 4.0).ToString("0.#", CultureInfo.InvariantCulture),
                Font, Brushes.DimGray, 4, y - 7);
        }

        PointF? previous = null;
        foreach (int[] point in _points)
        {
            float x = left + (float)point[0] / _maxTime * plotWidth;
            float y = bottom - (float)point[1] / _maxQueue * plotHeight;
            var current = new PointF(x, y);
            if (previous.HasValue) g.DrawLine(line, previous.Value, current);
            previous = current;
        }
        g.DrawString("Queue length (customers)", Font, text, left, 2);
        g.DrawString("Time (minutes)", Font, text, Math.Max(left, (left + right) / 2 - 32), bottom + 8);
        g.DrawString(_maxTime.ToString(CultureInfo.InvariantCulture), Font, text, right - 20, bottom + 8);
    }
}

internal sealed class EventTimelineChartControl : Control
{
    private IReadOnlyList<(int Time, int Arrivals, int Departures)> _points = Array.Empty<(int, int, int)>();
    private int _end = 1;
    private int _customers;

    public EventTimelineChartControl()
    {
        DoubleBuffered = true;
        Height = 230;
        BackColor = Color.White;
        MinimumSize = new Size(600, 170);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void SetData(IReadOnlyList<Customer> customers, int end)
    {
        _customers = customers.Count;
        _end = Math.Max(1, end);
        int arrivals = 0, departures = 0;
        var events = customers.SelectMany(customer => new[]
            {
                (customer.Arrival, Arrival: 1, Departure: 0),
                (customer.End, Arrival: 0, Departure: 1)
            })
            .GroupBy(item => item.Item1)
            .OrderBy(group => group.Key);
        var points = new List<(int, int, int)> { (0, 0, 0) };
        foreach (var group in events)
        {
            arrivals += group.Sum(item => item.Arrival);
            departures += group.Sum(item => item.Departure);
            points.Add((group.Key, arrivals, departures));
        }
        _points = points;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        if (_points.Count <= 1)
        {
            g.DrawString("Arrival/departure events appear after a simulation run.", Font, Brushes.Gray, 12, 12);
            return;
        }

        const int left = 58, rightMargin = 18, top = 36, bottomMargin = 36;
        int right = Math.Max(left + 1, Width - rightMargin);
        int bottom = Math.Max(top + 1, Height - bottomMargin);
        int width = right - left, height = bottom - top;
        using var grid = new Pen(Color.FromArgb(224, 231, 238));
        using var arrivalPen = new Pen(Color.FromArgb(15, 139, 141), 2.2f);
        using var departurePen = new Pen(Color.FromArgb(83, 113, 145), 2.2f);
        using var text = new SolidBrush(Color.FromArgb(17, 39, 68));
        g.DrawString("Cumulative customer events", Font, text, left, 3);
        for (int tick = 0; tick <= 4; tick++)
        {
            float y = bottom - height * tick / 4f;
            g.DrawLine(grid, left, y, right, y);
            g.DrawString((_customers * tick / 4.0).ToString("0.#", CultureInfo.InvariantCulture),
                Font, Brushes.DimGray, 2, y - 7);
        }
        g.DrawLine(Pens.Gray, left, top, left, bottom);
        g.DrawLine(Pens.Gray, left, bottom, right, bottom);
        DrawSeries(g, arrivalPen, point => point.Arrivals, left, bottom, width, height);
        DrawSeries(g, departurePen, point => point.Departures, left, bottom, width, height);
        g.DrawLine(arrivalPen, left + 6, 19, left + 24, 19);
        g.DrawString("Arrivals", Font, text, left + 28, 12);
        g.DrawLine(departurePen, left + 100, 19, left + 118, 19);
        g.DrawString("Departures", Font, text, left + 122, 12);
        g.DrawString("Time (minutes)", Font, text, Math.Max(left, (left + right) / 2 - 32), bottom + 7);
        g.DrawString(_end.ToString(CultureInfo.InvariantCulture), Font, text, right - 22, bottom + 7);
    }

    private void DrawSeries(Graphics g, Pen pen, Func<(int Time, int Arrivals, int Departures), int> value,
        int left, int bottom, int width, int height)
    {
        PointF? previous = null;
        foreach (var point in _points)
        {
            float x = left + (float)point.Time / _end * width;
            float y = bottom - (float)value(point) / Math.Max(1, _customers) * height;
            var current = new PointF(x, y);
            if (previous.HasValue) g.DrawLine(pen, previous.Value, current);
            previous = current;
        }
    }
}

internal sealed class ServerUtilizationChartControl : Control
{
    private IReadOnlyList<ServerRow> _rows = Array.Empty<ServerRow>();
    private int _window = 1;

    public ServerUtilizationChartControl()
    {
        DoubleBuffered = true;
        Height = 220;
        BackColor = Color.White;
        MinimumSize = new Size(600, 170);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void SetData(IReadOnlyList<ServerRow> rows, int window)
    {
        _rows = rows;
        _window = Math.Max(1, window);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        if (_rows.Count == 0)
        {
            g.DrawString("Server utilization appears after a simulation run.", Font, Brushes.Gray, 12, 12);
            return;
        }

        const int left = 54, rightMargin = 18, top = 36, bottomMargin = 42;
        int right = Math.Max(left + 1, Width - rightMargin);
        int bottom = Math.Max(top + 1, Height - bottomMargin);
        int width = right - left, height = bottom - top;
        using var grid = new Pen(Color.FromArgb(224, 231, 238));
        using var busy = new SolidBrush(Color.FromArgb(15, 139, 141));
        using var idle = new SolidBrush(Color.FromArgb(83, 113, 145));
        using var text = new SolidBrush(Color.FromArgb(17, 39, 68));
        g.DrawString("Busy (teal) / idle (blue) server time", Font, text, left, 4);
        for (int tick = 0; tick <= 4; tick++)
        {
            float y = bottom - height * tick / 4f;
            g.DrawLine(grid, left, y, right, y);
            g.DrawString($"{tick * 25}%", Font, Brushes.DimGray, 2, y - 7);
        }

        float slot = (float)width / _rows.Count;
        float barWidth = Math.Min(50, slot * 0.6f);
        for (int i = 0; i < _rows.Count; i++)
        {
            ServerRow row = _rows[i];
            float x = left + (i + 0.5f) * slot - barWidth / 2;
            float busyHeight = (float)Math.Clamp(row.Utilization, 0, 1) * height;
            float idleHeight = Math.Max(0, height - busyHeight);
            g.FillRectangle(busy, x, bottom - busyHeight, barWidth, busyHeight);
            if (idleHeight > 0) g.FillRectangle(idle, x, top, barWidth, idleHeight);
            DrawCentered(g, $"S{i + 1}{Environment.NewLine}{row.Busy}/{_window} min busy",
                new Rectangle((int)(left + i * slot), bottom + 3, (int)slot, 34), text);
            DrawCentered(g, $"{row.Utilization:P0}", new Rectangle((int)x - 8, top - 20, (int)barWidth + 16, 18), text);
        }
    }

    private static void DrawCentered(Graphics g, string text, Rectangle bounds, Brush brush)
    {
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, SystemFonts.DefaultFont, brush, bounds, format);
    }
}

internal sealed class SimulationLineChartControl : Control
{
    private IReadOnlyList<(double X, double Y)> _points = Array.Empty<(double, double)>();
    private string _title = "";
    private string _xLabel = "";
    private string _yLabel = "";

    public SimulationLineChartControl()
    {
        DoubleBuffered = true;
        Height = 210;
        BackColor = Color.White;
        MinimumSize = new Size(600, 160);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void SetData(string title, string xLabel, string yLabel, IReadOnlyList<(double X, double Y)> points)
    {
        _title = title;
        _xLabel = xLabel;
        _yLabel = yLabel;
        _points = points.Where(point => double.IsFinite(point.X) && double.IsFinite(point.Y)).ToArray();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        if (_points.Count == 0)
        {
            g.DrawString("Run a simulation to populate this chart.", Font, Brushes.Gray, 12, 12);
            return;
        }

        const int left = 54, rightMargin = 18, top = 32, bottomMargin = 38;
        int right = Math.Max(left + 1, Width - rightMargin);
        int bottom = Math.Max(top + 1, Height - bottomMargin);
        int width = right - left, height = bottom - top;
        double maxX = Math.Max(1, _points.Max(point => point.X));
        double maxY = Math.Max(1, _points.Max(point => point.Y));
        using var grid = new Pen(Color.FromArgb(224, 231, 238));
        using var line = new Pen(Color.FromArgb(15, 139, 141), 2);
        using var text = new SolidBrush(Color.FromArgb(17, 39, 68));
        g.DrawString(_title, Font, text, left, 4);
        for (int tick = 0; tick <= 4; tick++)
        {
            float y = bottom - height * tick / 4f;
            g.DrawLine(grid, left, y, right, y);
            g.DrawString((maxY * tick / 4).ToString("0.##", CultureInfo.InvariantCulture), Font, Brushes.DimGray, 2, y - 7);
        }
        g.DrawLine(Pens.Gray, left, top, left, bottom);
        g.DrawLine(Pens.Gray, left, bottom, right, bottom);
        PointF? previous = null;
        foreach (var point in _points)
        {
            var current = new PointF(left + (float)(point.X / maxX * width), bottom - (float)(point.Y / maxY * height));
            if (previous.HasValue) g.DrawLine(line, previous.Value, current);
            previous = current;
        }
        DrawCentered(g, _xLabel, new Rectangle(left, bottom + 7, width, 18), text);
        g.DrawString(_yLabel, Font, text, 2, top - 19);
    }

    private static void DrawCentered(Graphics g, string text, Rectangle bounds, Brush brush)
    {
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, SystemFonts.DefaultFont, brush, bounds, format);
    }
}
