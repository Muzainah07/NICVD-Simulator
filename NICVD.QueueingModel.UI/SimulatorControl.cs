using System.Drawing;
using System.Globalization;
using QueueSim.Logic;

namespace NICVD.QueueingModel.UI;

internal sealed class SimulatorControl : UserControl
{
    private readonly ComboBox _model = Combo("M/M/c", "M/G/c", "G/G/c");
    private readonly NumericUpDown _servers = Number(1, Limits.MaxServers, 2, 0);
    private readonly NumericUpDown _customers = Number(1, Limits.MaxCustomers, 30, 0);
    private readonly NumericUpDown _serverStart = Number(0, (decimal)Limits.MaxServerStart, 0, 0);
    private readonly ComboBox _arrivalDistribution = Combo("Uniform", "Normal");
    private readonly ComboBox _serviceDistribution = Combo("Uniform", "Normal");
    private readonly NumericUpDown _arrivalRate = Number(0.002m, (decimal)Limits.MaxMinutes, 0.4558m, 4);
    private readonly NumericUpDown _arrivalMin = Number(0, (decimal)Limits.MaxMinutes, 1, 2);
    private readonly NumericUpDown _arrivalMax = Number(0.01m, (decimal)Limits.MaxMinutes, 5, 2);
    private readonly NumericUpDown _arrivalMean = Number(0.01m, (decimal)Limits.MaxMinutes, 3, 2);
    private readonly NumericUpDown _arrivalStd = Number(0, (decimal)Limits.MaxMinutes, 1, 2);
    private readonly NumericUpDown _serviceRate = Number(0.002m, (decimal)Limits.MaxMinutes, 0.4906m, 4);
    private readonly NumericUpDown _serviceMin = Number(0, (decimal)Limits.MaxMinutes, 1, 2);
    private readonly NumericUpDown _serviceMax = Number(0.01m, (decimal)Limits.MaxMinutes, 5, 2);
    private readonly NumericUpDown _serviceMean = Number(0.01m, (decimal)Limits.MaxMinutes, 2, 2);
    private readonly NumericUpDown _serviceStd = Number(0, (decimal)Limits.MaxMinutes, 0.5m, 2);
    private readonly ComboBox _discipline = Combo("FIFO / non-priority", "Priority");
    private readonly ComboBox _preemption = Combo("Non-preemptive", "Preemptive resume");
    private readonly Label _arrivalModeNote = Note();
    private readonly Label _serviceModeNote = Note();
    private readonly Label _priorityNote = Note();
    private readonly Label _preview = Note();
    private readonly Label _staleStatus = Note();
    private readonly Label _summary = new()
    {
        AutoSize = true,
        MaximumSize = new Size(1000, 0),
        ForeColor = Color.FromArgb(31, 44, 59)
    };
    private readonly DataGridView _customersGrid = Grid();
    private readonly DataGridView _segmentsGrid = Grid();
    private readonly DataGridView _serversGrid = Grid();
    private readonly DataGridView _poissonGrid = Grid();
    private readonly DataGridView _sweepGrid = Grid();
    private readonly GanttChartViewport _gantt = new();
    private readonly QueueChartControl _queueChart = new();
    private readonly EventTimelineChartControl _eventTimeline = new();
    private readonly ServerUtilizationChartControl _utilizationChart = new();
    private readonly SampleHistogramControl _arrivalHistogram = new();
    private readonly SampleHistogramControl _serviceHistogram = new();
    private readonly SimulationLineChartControl _arrivalLine = new();
    private readonly SimulationLineChartControl _waitLine = new();
    private readonly SimulationLineChartControl _turnaroundLine = new();
    private readonly SimulationLineChartControl _serverSweepLine = new();
    private readonly TextBox _advice = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Width = 1000,
        Height = 130
    };
    private readonly Button _run = new()
    {
        Text = "Run Simulation",
        AutoSize = true,
        Padding = new Padding(12, 8, 12, 8),
        BackColor = Color.FromArgb(15, 139, 141),
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat
    };
    private readonly List<(Control Row, NumericUpDown[] Inputs)> _arrivalRows = new();
    private readonly List<(Control Row, NumericUpDown[] Inputs)> _serviceRows = new();
    private readonly List<Panel> _resizablePanels = new();
    private readonly Panel _poissonSection;
    private readonly Panel _ganttSection;
    private Control _customerCountRow = null!;
    private Control _arrivalDistributionRow = null!;
    private Control _serviceDistributionRow = null!;
    private Control _preemptionRow = null!;
    private Control _priorityNoteRow = null!;
    private FlowLayoutPanel _stack = null!;
    private bool _hasRun;

    public SimulatorControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(244, 247, 250);
        Padding = new Padding(26);

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };
        _stack = stack;
        Controls.Add(stack);
        stack.Controls.Add(Heading("Queueing Model Stochastic Simulation", "Configure the model, distributions, and scheduling options."));

        var configuration = AddCard(stack, "1. Simulation Configuration");
        Add(configuration, "Queueing model", _model);
        Add(configuration, "Number of servers (1-10)", _servers);
        _customerCountRow = Add(configuration, "Customers to generate (G/G/c, 1-150)", _customers);
        Add(configuration, "Servers start at (minutes)", _serverStart);

        var arrival = AddCard(stack, "2. Arrival Distribution");
        Add(arrival, "Original M-arrival behavior", _arrivalModeNote);
        _arrivalDistributionRow = Add(arrival, "G/G/c arrival distribution", _arrivalDistribution);
        _arrivalRows.Add((Add(arrival, "M-arrival rate λ (customers/minute)", _arrivalRate), new[] { _arrivalRate }));
        _arrivalRows.Add((Add(arrival, "Uniform arrival minimum / maximum", Pair(_arrivalMin, _arrivalMax)), new[] { _arrivalMin, _arrivalMax }));
        _arrivalRows.Add((Add(arrival, "Normal arrival mean / SD", Pair(_arrivalMean, _arrivalStd)), new[] { _arrivalMean, _arrivalStd }));

        var service = AddCard(stack, "3. Service Distribution");
        Add(service, "Original M-service behavior", _serviceModeNote);
        _serviceDistributionRow = Add(service, "G-service distribution", _serviceDistribution);
        _serviceRows.Add((Add(service, "M-service rate μ (services/minute)", _serviceRate), new[] { _serviceRate }));
        _serviceRows.Add((Add(service, "Uniform service minimum / maximum", Pair(_serviceMin, _serviceMax)), new[] { _serviceMin, _serviceMax }));
        _serviceRows.Add((Add(service, "Normal service mean / SD", Pair(_serviceMean, _serviceStd)), new[] { _serviceMean, _serviceStd }));

        var scheduling = AddCard(stack, "4. Scheduling Configuration");
        Add(scheduling, "Scheduling discipline", _discipline);
        _preemptionRow = Add(scheduling, "Priority service behavior", _preemption);
        _priorityNoteRow = Add(scheduling, "Original priority rule", _priorityNote);

        var run = AddCard(stack, "5. Run Simulation");
        Add(run, "Model check and estimated utilization", _preview);
        var runRow = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 6, 0, 0)
        };
        runRow.Controls.Add(_run);
        runRow.Controls.Add(_staleStatus);
        run.Controls.Add(runRow);

        stack.Controls.Add(Section("6. Simulation Statistics", _summary, 150));
        _ganttSection = Section("7. Gantt Chart (service intervals and idle periods)", _gantt, 290);
        stack.Controls.Add(_ganttSection);
        stack.Controls.Add(Section("Arrival and departure event timeline", _eventTimeline, 270));
        stack.Controls.Add(Section("Queue length over time", _queueChart, 260));
        stack.Controls.Add(Section("Server utilization and idle time", _utilizationChart, 260));
        stack.Controls.Add(Section("Arrival-time distribution", _arrivalHistogram, 270));
        stack.Controls.Add(Section("Service-time distribution", _serviceHistogram, 270));
        stack.Controls.Add(Section("Arrival time by customer", _arrivalLine, 250));
        stack.Controls.Add(Section("Waiting time by customer", _waitLine, 250));
        stack.Controls.Add(Section("Turnaround time by customer", _turnaroundLine, 250));
        _poissonSection = Section("Poisson inter-arrival lookup table (M arrivals)", _poissonGrid, 300);
        _poissonSection.Visible = false;
        stack.Controls.Add(_poissonSection);
        stack.Controls.Add(Section("8. Customer-Level Results", _customersGrid, 300));
        stack.Controls.Add(Section("Service segments", _segmentsGrid, 300));
        stack.Controls.Add(Section("Server-wise performance", _serversGrid, 270));
        stack.Controls.Add(Section("What-if server comparison", _sweepGrid, 230));
        stack.Controls.Add(Section("Average wait by server count", _serverSweepLine, 250));
        stack.Controls.Add(Section("9. Recommendations and preemption log", _advice, 190));

        stack.SizeChanged += (_, _) => ResizeLayout(stack);
        _model.SelectedIndexChanged += (_, _) => UpdateFields();
        _arrivalDistribution.SelectedIndexChanged += (_, _) => UpdateFields();
        _serviceDistribution.SelectedIndexChanged += (_, _) => UpdateFields();
        _discipline.SelectedIndexChanged += (_, _) => UpdateFields();
        _preemption.SelectedIndexChanged += (_, _) => MarkChanged();
        foreach (NumericUpDown input in new[]
        {
            _servers, _customers, _serverStart, _arrivalRate, _arrivalMin, _arrivalMax,
            _arrivalMean, _arrivalStd, _serviceRate, _serviceMin, _serviceMax,
            _serviceMean, _serviceStd
        })
            input.ValueChanged += (_, _) => MarkChanged();
        _run.Click += async (_, _) => await RunSimulation();
        UpdateFields();
        ResizeLayout(stack);
    }

    private FlowLayoutPanel AddCard(FlowLayoutPanel stack, string title)
    {
        var card = Card(title);
        _resizablePanels.Add(card);
        stack.Controls.Add(card);
        return card;
    }

    private void ResizeLayout(FlowLayoutPanel stack)
    {
        int width = Math.Max(520, stack.ClientSize.Width - 16);
        foreach (Panel panel in _resizablePanels)
        {
            panel.MinimumSize = new Size(width, 0);
            panel.Width = width;
            if (panel is FlowLayoutPanel flow)
            {
                foreach (Control child in flow.Controls)
                {
                    if (child is FlowLayoutPanel row && row.Controls.Count > 1 &&
                        row.Controls[0] is Label label)
                    {
                        int rowWidth = Math.Max(320, width - panel.Padding.Horizontal - 8);
                        int inputWidth = Math.Max(120, rowWidth - label.Width - label.Margin.Horizontal - 8);
                        row.Width = rowWidth;
                        row.MaximumSize = new Size(rowWidth, 0);

                        if (row.Controls[1] is FlowLayoutPanel pair)
                        {
                            pair.Width = inputWidth;
                            pair.MaximumSize = new Size(inputWidth, 0);
                            foreach (Control input in pair.Controls)
                                if (input is NumericUpDown number)
                                    number.Width = Math.Max(120, Math.Min(220, inputWidth - 6));
                        }
                        else if (row.Controls[1] is NumericUpDown number)
                            number.Width = Math.Min(220, inputWidth);
                        else if (row.Controls[1] is ComboBox combo)
                            combo.Width = Math.Min(260, inputWidth);
                        else if (row.Controls[1] is Label note)
                            note.MaximumSize = new Size(inputWidth, 0);
                    }
                    else if (child is FlowLayoutPanel actions)
                    {
                        actions.Width = Math.Max(320, width - panel.Padding.Horizontal - 8);
                        actions.MaximumSize = new Size(actions.Width, 0);
                    }
                }
            }
        }

        foreach (Control control in stack.Controls)
            if (control is Panel panel)
                panel.Width = width;
        foreach (Panel panel in _resizablePanels)
            panel.PerformLayout();
        stack.PerformLayout();

        int contentWidth = Math.Max(320, width - 48);
        _summary.MaximumSize = new Size(contentWidth, 0);
        _advice.Width = contentWidth;
        _customersGrid.Width = contentWidth;
        _segmentsGrid.Width = contentWidth;
        _serversGrid.Width = contentWidth;
        _poissonGrid.Width = contentWidth;
        _sweepGrid.Width = contentWidth;
        _gantt.Width = contentWidth;
        _queueChart.Width = contentWidth;
        _eventTimeline.Width = contentWidth;
        _utilizationChart.Width = contentWidth;
        _arrivalHistogram.Width = contentWidth;
        _serviceHistogram.Width = contentWidth;
        _arrivalLine.Width = contentWidth;
        _waitLine.Width = contentWidth;
        _turnaroundLine.Width = contentWidth;
        _serverSweepLine.Width = contentWidth;
    }

    private void UpdateFields()
    {
        bool generalArrival = _model.SelectedIndex == 2;
        bool exponentialService = _model.SelectedIndex == 0;
        _customerCountRow.Visible = generalArrival;
        _arrivalDistributionRow.Visible = generalArrival;
        _serviceDistributionRow.Visible = !exponentialService;

        SetRows(_arrivalRows, generalArrival ? _arrivalDistribution.SelectedIndex + 1 : 0);
        SetRows(_serviceRows, exponentialService ? 0 : _serviceDistribution.SelectedIndex + 1);

        _arrivalModeNote.Text = generalArrival
            ? "G/G/c uses the selected Uniform or Normal distribution for inter-arrival gaps."
            : "M arrivals use the original Poisson lookup table for inter-arrival gaps; its rows determine the generated customer count.";
        _serviceModeNote.Text = exponentialService
            ? "M service uses the original exponential service-time formula."
            : "M/G/c and G/G/c use the selected Uniform or Normal service-time distribution.";

        bool priority = _discipline.SelectedIndex == 1;
        _preemptionRow.Visible = priority;
        _priorityNoteRow.Visible = priority;
        _priorityNote.Text = "The original engine assigns priorities 1-3 at random (1 is highest); equal priorities retain arrival order.";
        if (!priority && _preemption.SelectedIndex != 0)
            _preemption.SelectedIndex = 0;

        foreach (Panel panel in _resizablePanels)
            panel.PerformLayout();
        _stack.PerformLayout();
        MarkChanged();
    }

    private static void SetRows(List<(Control Row, NumericUpDown[] Inputs)> rows, int selected)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool visible = i == selected;
            rows[i].Row.Visible = visible;
            foreach (NumericUpDown input in rows[i].Inputs)
                input.Enabled = visible;
        }
    }

    private void MarkChanged()
    {
        if (_hasRun)
            _staleStatus.Text = "Settings changed; run the simulation again to refresh the results.";
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        Settings settings = CreateSettings();
        List<string> errors = Validator.Check(settings);
        if (errors.Count > 0)
        {
            _preview.Text = string.Join(" ", errors);
            return;
        }

        Preview preview = Simulator.GetPreview(settings);
        string stability = preview.Stability switch
        {
            "ok" => "Stable",
            "warn" => "High utilization",
            _ => "Unstable"
        };
        _preview.Text =
            $"Estimated customers: {preview.Customers:N0} | λ: {preview.ArrivalRate:F4}/min | " +
            $"μ: {preview.ServiceRate:F4}/min/server | ρ: {preview.Utilization:P2} | {stability}";
    }

    private async Task RunSimulation()
    {
        _run.Enabled = false;
        _staleStatus.Text = "Running simulation...";
        try
        {
            Settings settings = CreateSettings();
            List<string> errors = Validator.Check(settings);
            if (errors.Count > 0)
                throw new ArgumentException(string.Join(Environment.NewLine, errors));

            RunResult result = await Task.Run(() => Simulator.Run(settings));
            ShowResult(settings, result);
            _hasRun = true;
            _staleStatus.Text = $"Showing original-engine results for {result.Summary.TotalCustomers:N0} customers.";
        }
        catch (Exception ex)
        {
            _staleStatus.Text = "Simulation did not complete.";
            MessageBox.Show(ex.Message, "Simulation could not run", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _run.Enabled = true;
        }
    }

    private Settings CreateSettings()
    {
        string model = _model.SelectedIndex switch { 0 => "MM", 1 => "MG", _ => "GG" };
        string arrivalKind = model == "GG" ? DistributionKind(_arrivalDistribution) : "M";
        string serviceKind = model == "MM" ? "M" : DistributionKind(_serviceDistribution);
        double arrivalMean = arrivalKind == "U"
            ? ((double)_arrivalMin.Value + (double)_arrivalMax.Value) / 2
            : (double)_arrivalMean.Value;
        double serviceMean = serviceKind == "U"
            ? ((double)_serviceMin.Value + (double)_serviceMax.Value) / 2
            : (double)_serviceMean.Value;

        return new Settings
        {
            Model = model,
            Servers = (int)_servers.Value,
            Customers = (int)_customers.Value,
            ServerStart = (double)_serverStart.Value,
            ArrivalDist = arrivalKind,
            ServiceDist = serviceKind,
            ArrivalRate = (double)_arrivalRate.Value,
            ServiceRate = (double)_serviceRate.Value,
            ArrivalMin = (double)_arrivalMin.Value,
            ArrivalMax = (double)_arrivalMax.Value,
            ArrivalMean = arrivalMean,
            ArrivalStd = (double)_arrivalStd.Value,
            ServiceMin = (double)_serviceMin.Value,
            ServiceMax = (double)_serviceMax.Value,
            ServiceMean = serviceMean,
            ServiceStd = (double)_serviceStd.Value,
            Priority = _discipline.SelectedIndex == 1,
            Preemptive = _discipline.SelectedIndex == 1 && _preemption.SelectedIndex == 1
        };
    }

    private void ShowResult(Settings settings, RunResult result)
    {
        RunSummary s = result.Summary;
        Preview preview = Simulator.GetPreview(settings);
        _summary.Text =
            $"Customers: {s.TotalCustomers:N0} | Arrivals: {s.TotalCustomers:N0} | Departures: {s.TotalCustomers:N0} | Servers: {result.Servers}\n" +
            $"Arrival rate: {preview.ArrivalRate:F4}/min | Service rate: {preview.ServiceRate:F4}/min/server | " +
            $"Average wait: {s.AvgWait:F2} min | Average time in system: {s.AvgTurnaround:F2} min\n" +
            $"Average queue length: {s.AvgQueueLength:F2} | Server utilization: {s.SystemUtilization:P2} | " +
            $"Total server idle time: {result.Total.Idle:F2} min\n" +
            $"Peak queue: {s.PeakQueue} | Customers who waited: {s.CustomersWaited:N0} ({s.PercentWaited:F1}%) | Last departure: {result.Span} min";

        Fill(_customersGrid,
            new[] { "Customer", "R arrival", "Inter-arrival", "Arrival", "R service", "Service", "Service start", "Departure", "Wait", "Turnaround", "Response", "Priority", "Server(s)" },
            result.Customers.Select(customer => new object[]
            {
                customer.Id, customer.RanArrival, customer.InterArrival, customer.Arrival,
                customer.RanService, customer.Service, customer.Start, customer.End,
                customer.Wait, customer.Turnaround, customer.Response,
                settings.Priority ? customer.Priority : "—",
                string.Join(", ", customer.ServersUsed.Select(server => (server + 1).ToString(CultureInfo.InvariantCulture)))
            }));
        TableAverages averages = result.Averages;
        _customersGrid.Rows.Add("Average", "", averages.InterArrival, averages.Arrival, "",
            averages.Service, averages.Start, averages.End, averages.Wait, averages.Turnaround,
            averages.Response, "", "");

        _gantt.SetData(result.Segments, result.Servers, result.Span, result.ServerStart, settings.Priority);
        _ganttSection.Height = GanttChartViewport.RequiredSectionHeight(result.Servers);
        _queueChart.SetData(result.Queue);
        _eventTimeline.SetData(result.Customers, result.Span);
        int activeWindow = Stats.Window(result.Span, result.ServerStart);
        _utilizationChart.SetData(result.ServerRows, activeWindow);
        _arrivalHistogram.SetData("Customer interarrival-time frequency",
            result.Customers.Skip(1).Select(customer => (double)customer.InterArrival).ToArray());
        _serviceHistogram.SetData("Customer service-time frequency",
            result.Customers.Select(customer => (double)customer.Service).ToArray());
        _arrivalLine.SetData("Arrival time by customer", "Customer number", "Arrival time (minutes)",
            result.Customers.Select(customer => ((double)customer.Id, (double)customer.Arrival)).ToArray());
        _waitLine.SetData("Waiting time by customer", "Customer number", "Waiting time (minutes)",
            result.Customers.Select(customer => ((double)customer.Id, (double)customer.Wait)).ToArray());
        _turnaroundLine.SetData("Turnaround time by customer", "Customer number", "Time in system (minutes)",
            result.Customers.Select(customer => ((double)customer.Id, (double)customer.Turnaround)).ToArray());
        _serverSweepLine.SetData("Average waiting time by server count", "Number of servers", "Average wait (minutes)",
            result.Sweep.Select(point => ((double)point.Servers, point.Wait)).ToArray());

        Fill(_segmentsGrid, new[] { "Customer", "Server", "Service start", "Service end", "Duration" },
            result.Segments.Select(segment => new object[]
            {
                segment.Id, segment.Server + 1, segment.Start, segment.End, segment.End - segment.Start
            }));

        var serverHeaders = new List<string> { "Server", "Customers served" };
        if (settings.Priority)
            serverHeaders.AddRange(new[] { "Priority 1", "Priority 2", "Priority 3" });
        serverHeaders.AddRange(new[] { "Busy (min)", "Idle (min)", "Utilization" });
        var serverRows = result.ServerRows.Select((row, index) => ServerValues(index + 1, row, settings.Priority)).ToList();
        serverRows.Add(ServerValues("All", result.Total, settings.Priority));
        Fill(_serversGrid, serverHeaders.ToArray(), serverRows);
        Fill(_sweepGrid, new[] { "Servers", "Average wait (min)", "Utilization" },
            result.Sweep.Select(point => new object[] { point.Servers, point.Wait, point.Utilization }));

        _poissonSection.Visible = result.PoissonTable != null;
        Fill(_poissonGrid, new[] { "Inter-arrival minutes (x)", "P(x)", "Cumulative probability", "Lookup lower bound" },
            (result.PoissonTable ?? new()).Select(row => new object[] { row.X, row.P, row.Cumulative, row.Lookup }));
        string recommendations = string.Join(Environment.NewLine + Environment.NewLine,
            result.Recommendations.Select(advice => advice.Title + Environment.NewLine + advice.Text));
        string preemptions = result.PreemptionLog.Count > 0
            ? Environment.NewLine + Environment.NewLine + "PREEMPTION EVENTS" + Environment.NewLine +
              string.Join(Environment.NewLine, result.PreemptionLog)
            : "";
        _advice.Text = recommendations + preemptions;
    }

    private static object[] ServerValues(object server, ServerRow row, bool priority)
    {
        var values = new List<object> { server, row.Served };
        if (priority)
            values.AddRange(new object[] { row.Priority1, row.Priority2, row.Priority3 });
        values.AddRange(new object[] { row.Busy, row.Idle, row.Utilization });
        return values.ToArray();
    }

    private static string DistributionKind(ComboBox distribution) =>
        distribution.SelectedIndex == 0 ? "U" : "N";

    private void Fill(DataGridView grid, string[] headers, IEnumerable<object[]> rows)
    {
        grid.Columns.Clear();
        foreach (string header in headers)
            grid.Columns.Add(header, header);
        grid.Rows.Clear();
        foreach (object[] row in rows)
            grid.Rows.Add(row);
    }

    private static ComboBox Combo(params string[] values)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        combo.Items.AddRange(values.Cast<object>().ToArray());
        combo.SelectedIndex = 0;
        return combo;
    }

    private static NumericUpDown Number(decimal min, decimal max, decimal value, int decimals) => new()
    {
        Minimum = min,
        Maximum = max,
        Value = value,
        DecimalPlaces = decimals,
        Increment = decimals == 0 ? 1 : 0.1m,
        Width = 220,
        ThousandsSeparator = true
    };

    private static Label Heading(string title, string subtitle) => new()
    {
        Text = title + "\n" + subtitle,
        AutoSize = true,
        Font = new Font("Segoe UI", 13, FontStyle.Bold),
        ForeColor = Color.FromArgb(17, 39, 68),
        Margin = new Padding(0, 0, 0, 16)
    };

    private static FlowLayoutPanel Card(string title)
    {
        var card = new FlowLayoutPanel
        {
            Width = 1080,
            MinimumSize = new Size(520, 0),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(18),
            Margin = new Padding(0, 0, 0, 14)
        };
        card.Controls.Add(new Label
        {
            Text = title,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold),
            ForeColor = Color.FromArgb(17, 39, 68),
            Margin = new Padding(0, 0, 0, 8)
        });
        return card;
    }

    private static Label Note() => new()
    {
        AutoSize = true,
        MaximumSize = new Size(760, 0),
        ForeColor = Color.FromArgb(104, 119, 137),
        Margin = new Padding(0, 6, 0, 6)
    };

    private static Control Add(Control parent, string label, Control control)
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 2, 0, 2),
            Padding = new Padding(0, 2, 0, 2)
        };
        row.Controls.Add(new Label
        {
            Text = label,
            Width = 310,
            MinimumSize = new Size(240, 30),
            AutoSize = false,
            Height = 30,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(31, 44, 59),
            Margin = new Padding(0, 4, 12, 4)
        });
        control.Margin = new Padding(0, 4, 0, 4);
        row.Controls.Add(control);
        parent.Controls.Add(row);
        return row;
    }

    private static Control Pair(Control first, Control second)
    {
        var pair = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = Padding.Empty
        };
        pair.Controls.Add(first);
        pair.Controls.Add(second);
        return pair;
    }

    private static Panel Section(string title, Control content, int height)
    {
        var section = new Panel
        {
            Width = 1080,
            Height = height,
            BackColor = Color.White,
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 0, 14)
        };
        section.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 30,
            Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold),
            ForeColor = Color.FromArgb(17, 39, 68)
        });
        content.Dock = DockStyle.Fill;
        section.Controls.Add(content);
        return section;
    }

    private static DataGridView Grid() => new()
    {
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
        BackgroundColor = Color.White,
        RowHeadersVisible = false,
        ScrollBars = ScrollBars.Both,
        Height = 250,
        Width = 1000
    };
}
