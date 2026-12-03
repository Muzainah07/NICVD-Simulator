using System.Drawing;
using System.Globalization;
using QueueSim.Logic;
using QueueingModel;

namespace NICVD.QueueingModel.UI;

internal sealed class CalculatorControl : UserControl
{
    private readonly ComboBox _model = Combo("M/M/1", "M/G/1", "G/G/1", "M/M/2", "M/G/2", "G/G/2");
    private readonly ComboBox _inputMethod = Combo("Manual parameters", "Upload CSV", "Random data generation");
    private readonly NumericUpDown _gap = Number(0.01m, 1000000m, 2.2m, 3);
    private readonly NumericUpDown _service = Number(0.01m, 1000000m, 2.0m, 3);
    private readonly NumericUpDown _ca = Number(0m, 1000m, 1m, 3);
    private readonly NumericUpDown _cs = Number(0m, 1000m, 1m, 3);
    private readonly NumericUpDown _customers = Number(1m, int.MaxValue, 100m, 0);
    private readonly NumericUpDown _servers = Number(1m, 2m, 1m, 0);
    private readonly ComboBox _arrivalDistribution = Combo("Exponential", "Geometric", "Uniform", "Normal", "Erlang");
    private readonly ComboBox _serviceDistribution = Combo("Exponential", "Geometric", "Uniform", "Normal", "Erlang");
    private readonly NumericUpDown _arrivalRate = Number(0.002m, 1000m, 0.4558m, 4);
    private readonly NumericUpDown _arrivalGeometricMean = Number(1m, 500m, 3m, 2);
    private readonly NumericUpDown _arrivalMin = Number(0m, 500m, 1m, 2);
    private readonly NumericUpDown _arrivalMax = Number(0.01m, 500m, 5m, 2);
    private readonly NumericUpDown _arrivalMean = Number(0.01m, 500m, 3m, 2);
    private readonly NumericUpDown _arrivalStd = Number(0m, 500m, 1m, 2);
    private readonly NumericUpDown _arrivalErlangMean = Number(0.01m, 500m, 3m, 2);
    private readonly NumericUpDown _arrivalShape = Number(1m, 500m, 2m, 0);
    private readonly NumericUpDown _serviceRate = Number(0.002m, 1000m, 0.4906m, 4);
    private readonly NumericUpDown _serviceGeometricMean = Number(1m, 500m, 2m, 2);
    private readonly NumericUpDown _serviceMin = Number(0m, 500m, 1m, 2);
    private readonly NumericUpDown _serviceMax = Number(0.01m, 500m, 5m, 2);
    private readonly NumericUpDown _serviceMean = Number(0.01m, 500m, 2m, 2);
    private readonly NumericUpDown _serviceStd = Number(0m, 500m, 0.5m, 2);
    private readonly NumericUpDown _serviceErlangMean = Number(0.01m, 500m, 2m, 2);
    private readonly NumericUpDown _serviceShape = Number(1m, 500m, 2m, 0);
    private readonly TextBox _seed = new() { Width = 180, PlaceholderText = "Optional integer seed" };
    private readonly Label _source = new() { AutoSize = true, ForeColor = Color.FromArgb(104, 119, 137), Text = "Source: manual inputs" };
    private readonly Label _output = new() { AutoSize = true, Font = new Font("Segoe UI", 10), ForeColor = Color.FromArgb(31, 44, 59), MaximumSize = new Size(1000, 0) };
    private readonly QueueMetricsChartControl _metricsChart = new() { Width = 1000, Height = 230 };
    private readonly SampleHistogramControl _arrivalChart = new() { Width = 495, Height = 230 };
    private readonly SampleHistogramControl _serviceChart = new() { Width = 495, Height = 230 };
    private readonly GanttChartViewport _gantt = new() { Width = 1000, Height = 250 };
    private readonly QueueChartControl _queueChart = new() { Width = 1000, Height = 230 };
    private readonly DataGridView _customerGrid = Grid();
    private readonly List<Control> _manualRows = new();
    private readonly List<(Control Row, NumericUpDown[] Inputs)> _arrivalParameterRows = new();
    private readonly List<(Control Row, NumericUpDown[] Inputs)> _serviceParameterRows = new();
    private readonly List<Panel> _responsiveCards = new();
    private readonly Button _loadCsv = new() { Text = "Load CSV", AutoSize = true, BackColor = Color.FromArgb(229, 246, 245), FlatStyle = FlatStyle.Flat, Padding = new Padding(12, 7, 12, 7) };
    private readonly Button _calculate = new() { Text = "Calculate Queue", AutoSize = true, BackColor = Color.FromArgb(15, 139, 141), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Padding = new Padding(12, 7, 12, 7) };
    private readonly Panel _randomPanel = new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Width = 1000 };
    private readonly FlowLayoutPanel _eventPanel = new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.TopDown, WrapContents = false, Visible = false };
    private CalculatorCsvData? _csvData;

    public CalculatorControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(244, 247, 250);
        Padding = new Padding(28);

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };
        Controls.Add(stack);
        stack.Controls.Add(Heading("Queueing Calculator", "Calculate with manual parameters, uploaded customer records, or reproducible generated data."));

        Panel inputCard = Card();
        _responsiveCards.Add(inputCard);
        AddRow(inputCard, "Queueing model", _model);
        AddRow(inputCard, "Input method", _inputMethod);
        _manualRows.Add(AddRow(inputCard, "Mean inter-arrival time", _gap));
        _manualRows.Add(AddRow(inputCard, "Mean service time", _service));
        _manualRows.Add(AddRow(inputCard, "Arrival coefficient of variation (Ca)", _ca));
        _manualRows.Add(AddRow(inputCard, "Service coefficient of variation (Cs)", _cs));

        AddRow(_randomPanel, "Customers to generate", _customers);
        AddRow(_randomPanel, "Number of servers (model selection)", _servers);
        AddRow(_randomPanel, "Arrival-time distribution", _arrivalDistribution);
        AddParameterRow(_randomPanel, "Arrival exponential rate λ", _arrivalRate, _arrivalParameterRows);
        AddParameterRow(_randomPanel, "Arrival geometric mean (minutes)", _arrivalGeometricMean, _arrivalParameterRows);
        AddParameterRow(_randomPanel, "Arrival uniform minimum / maximum", Pair(_arrivalMin, _arrivalMax), _arrivalParameterRows, _arrivalMin, _arrivalMax);
        AddParameterRow(_randomPanel, "Arrival normal mean / SD", Pair(_arrivalMean, _arrivalStd), _arrivalParameterRows, _arrivalMean, _arrivalStd);
        AddParameterRow(_randomPanel, "Arrival Erlang mean / shape", Pair(_arrivalErlangMean, _arrivalShape), _arrivalParameterRows, _arrivalErlangMean, _arrivalShape);
        AddRow(_randomPanel, "Service-time distribution", _serviceDistribution);
        AddParameterRow(_randomPanel, "Service exponential rate μ", _serviceRate, _serviceParameterRows);
        AddParameterRow(_randomPanel, "Service geometric mean (minutes)", _serviceGeometricMean, _serviceParameterRows);
        AddParameterRow(_randomPanel, "Service uniform minimum / maximum", Pair(_serviceMin, _serviceMax), _serviceParameterRows, _serviceMin, _serviceMax);
        AddParameterRow(_randomPanel, "Service normal mean / SD", Pair(_serviceMean, _serviceStd), _serviceParameterRows, _serviceMean, _serviceStd);
        AddParameterRow(_randomPanel, "Service Erlang mean / shape", Pair(_serviceErlangMean, _serviceShape), _serviceParameterRows, _serviceErlangMean, _serviceShape);
        AddRow(_randomPanel, "Random seed (optional)", _seed);
        inputCard.Controls.Add(_randomPanel);

        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 12, 0, 0) };
        _loadCsv.Click += (_, _) => LoadCsv();
        _calculate.Click += (_, _) => Calculate();
        actions.Controls.Add(_loadCsv);
        actions.Controls.Add(_calculate);
        actions.Controls.Add(_source);
        inputCard.Controls.Add(actions);
        stack.Controls.Add(inputCard);

        Panel resultCard = Card();
        _responsiveCards.Add(resultCard);
        var resultContent = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Dock = DockStyle.Top
        };
        resultContent.Controls.Add(new Label { Text = "Results", AutoSize = true, Font = new Font("Segoe UI Semibold", 13, FontStyle.Bold), ForeColor = Color.FromArgb(17, 39, 68) });
        _output.Padding = new Padding(0, 10, 0, 0);
        resultContent.Controls.Add(_output);
        resultContent.Controls.Add(_metricsChart);
        var histograms = new FlowLayoutPanel { AutoSize = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, Width = 1020 };
        histograms.Controls.Add(_arrivalChart);
        histograms.Controls.Add(_serviceChart);
        _eventPanel.Controls.Add(histograms);
        _eventPanel.Controls.Add(Section("Queue length over time", _queueChart));
        _eventPanel.Controls.Add(Section("Customer service Gantt chart", _gantt));
        _eventPanel.Controls.Add(Section("Customer arrival, waiting, service and departure results", _customerGrid));
        resultContent.Controls.Add(_eventPanel);
        resultCard.Controls.Add(resultContent);
        stack.Controls.Add(resultCard);

        void ResizeLayout()
        {
            int width = Math.Max(500, stack.ClientSize.Width - 24);
            foreach (Panel card in _responsiveCards)
            {
                card.MinimumSize = new Size(width, 0);
                card.Width = width;
            }
            _randomPanel.Width = width - 40;
            _randomPanel.MinimumSize = new Size(width - 40, 0);
            histograms.Width = width - 40;
            _eventPanel.Width = width - 40;
            _eventPanel.MinimumSize = new Size(width - 40, 0);
            resultContent.Width = width - 40;
            _output.MaximumSize = new Size(width - 48, 0);
            _metricsChart.Width = width - 48;
            _gantt.Width = width - 48;
            _queueChart.Width = width - 48;
            _customerGrid.Width = width - 48;
            _arrivalChart.Width = Math.Max(260, (width - 72) / 2);
            _serviceChart.Width = _arrivalChart.Width;
        }
        stack.SizeChanged += (_, _) => ResizeLayout();

        _inputMethod.SelectedIndexChanged += (_, _) => UpdateInputMethod();
        _model.SelectedIndexChanged += (_, _) => UpdateFields();
        _arrivalDistribution.SelectedIndexChanged += (_, _) => UpdateFields();
        _serviceDistribution.SelectedIndexChanged += (_, _) => UpdateFields();
        _gap.ValueChanged += (_, _) => ClearCsvVariances();
        _service.ValueChanged += (_, _) => ClearCsvVariances();
        _ca.ValueChanged += (_, _) => ClearCsvVariances();
        _cs.ValueChanged += (_, _) => ClearCsvVariances();
        _servers.ValueChanged += (_, _) => SetModelServers();
        UpdateInputMethod();
        UpdateFields();
        ResizeLayout();
    }

    private void ClearCsvVariances()
    {
        if (_inputMethod.SelectedIndex == 0)
        {
            _csvData = null;
            _source.Text = "Source: manual inputs";
        }
    }

    private void UpdateInputMethod()
    {
        int method = _inputMethod.SelectedIndex;
        foreach (Control row in _manualRows) row.Visible = method == 0;
        _randomPanel.Visible = method == 2;
        _loadCsv.Visible = method == 1;
        _source.Text = method switch
        {
            1 => _csvData == null ? "Choose a CSV containing arrival, start and end columns." : _source.Text,
            2 => "Generated customer records are created when Calculate is clicked.",
            _ => _csvData == null ? "Source: manual inputs" : _source.Text
        };
        UpdateFields();
    }

    private void UpdateFields()
    {
        string model = _model.SelectedItem?.ToString() ?? "M/M/1";
        bool arrivalIsGeneral = model.StartsWith("G/G", StringComparison.Ordinal);
        bool serviceIsGeneral = model.Contains("/G/", StringComparison.Ordinal);
        _arrivalDistribution.Enabled = arrivalIsGeneral;
        _serviceDistribution.Enabled = serviceIsGeneral;
        SetParameterRows(_arrivalParameterRows, _arrivalDistribution.SelectedIndex, arrivalIsGeneral);
        SetParameterRows(_serviceParameterRows, _serviceDistribution.SelectedIndex, serviceIsGeneral);

        int selectedServers = model.EndsWith("/2", StringComparison.Ordinal) ? 2 : 1;
        if (_servers.Value != selectedServers) _servers.Value = selectedServers;
        _servers.Enabled = _inputMethod.SelectedIndex == 2;
    }

    private void SetParameterRows(List<(Control Row, NumericUpDown[] Inputs)> rows, int selected, bool enabled)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool rowEnabled = enabled && i == selected;
            rows[i].Row.Visible = rowEnabled;
            rows[i].Row.Enabled = rowEnabled;
            foreach (NumericUpDown input in rows[i].Inputs) input.Enabled = rowEnabled;
        }
    }

    private void SetModelServers()
    {
        if (_inputMethod.SelectedIndex != 2 || _model.SelectedItem is not string model) return;
        string family = model[..^1];
        string updated = family + ((int)_servers.Value).ToString(CultureInfo.InvariantCulture);
        if (updated != model) _model.SelectedItem = updated;
    }

    private void LoadCsv()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            Title = "Select patient data CSV"
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try
        {
            CalculatorCsvData data = CalculatorService.ReadCsv(dialog.FileName);
            _csvData = data;
            _gap.Value = Clamp(_gap, (decimal)data.MeanGap);
            _service.Value = Clamp(_service, (decimal)data.MeanService);
            _ca.Value = Clamp(_ca, (decimal)data.ArrivalCv);
            _cs.Value = Clamp(_cs, (decimal)data.ServiceCv);
            _source.Text = $"Loaded {data.Count:N0} records: {Path.GetFileName(dialog.FileName)}";
            _eventPanel.Visible = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "CSV could not be loaded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void Calculate()
    {
        try
        {
            switch (_inputMethod.SelectedIndex)
            {
                case 1:
                    CalculateCsv();
                    break;
                case 2:
                    CalculateGenerated();
                    break;
                default:
                    CalculateManual();
                    break;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to calculate", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void CalculateManual()
    {
        CalculatorResult result = CalculatorService.Calculate(
            SelectedModel(), (double)_gap.Value, (double)_service.Value, (double)_ca.Value, (double)_cs.Value);
        _output.Text = FormatResult(result);
        _metricsChart.SetMetrics(ToMetrics(result));
        _eventPanel.Visible = false;
    }

    private void CalculateCsv()
    {
        CalculatorCsvData data = _csvData
            ?? throw new InvalidOperationException("Load a CSV before calculating with the CSV input method.");
        CalculatorResult result = CalculatorService.Calculate(
            SelectedModel(), data.MeanGap, data.MeanService, data.ArrivalCv, data.ServiceCv,
            data.ArrivalVariance, data.ServiceVariance, data.ServiceRangeVariance);
        RunResult simulation = Simulator.Run(CreateCsvSettings(data), data.Customers.ToList());
        _output.Text = FormatResult(result) + Environment.NewLine + Environment.NewLine + FormatSimulation(simulation);
        _metricsChart.SetMetrics(ToMetrics(result));
        ShowEvents(simulation);
    }

    private void CalculateGenerated()
    {
        int? seed = null;
        if (!string.IsNullOrWhiteSpace(_seed.Text))
        {
            if (!int.TryParse(_seed.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedSeed))
                throw new ArgumentException("Random seed must be a whole integer.");
            seed = parsedSeed;
        }

        Settings settings = CreateGeneratedSettings();
        List<Customer> generatedCustomers = CalculatorService.GenerateCustomers(
            settings,
            (int)_customers.Value,
            (int)_arrivalShape.Value,
            (int)_serviceShape.Value,
            seed);
        RunResult simulation = Simulator.Run(settings, generatedCustomers);
        ShowEvents(simulation);
        string report = FormatSimulation(simulation);
        IReadOnlyList<double> gaps = simulation.Customers.Skip(1).Select(c => (double)c.InterArrival).ToArray();
        IReadOnlyList<double> services = simulation.Customers.Select(c => (double)c.Service).ToArray();

        double meanGap = gaps.Count > 0 && gaps.Average() > 0 ? gaps.Average() : ModelInfo.MeanGap(settings);
        double meanService = services.Average();
        if (meanService <= 0) throw new InvalidOperationException("Generated service-time sample has no positive mean.");
        double arrivalVariance = Variance(gaps);
        double serviceVariance = Variance(services);
        double arrivalCv = arrivalVariance <= 0 ? 0 : Math.Sqrt(arrivalVariance) / meanGap;
        double serviceCv = serviceVariance <= 0 ? 0 : Math.Sqrt(serviceVariance) / meanService;
        double? serviceRangeVariance = ServiceKind() == "U"
            ? Math.Pow((double)(_serviceMax.Value - _serviceMin.Value), 2) / 12
            : serviceVariance;

        try
        {
            CalculatorResult result = CalculatorService.Calculate(
                SelectedModel(), meanGap, meanService, arrivalCv, serviceCv,
                arrivalVariance, serviceVariance, serviceRangeVariance);
            _metricsChart.SetMetrics(ToMetrics(result));
            _output.Text = FormatResult(result) + Environment.NewLine + Environment.NewLine + report;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("unstable", StringComparison.OrdinalIgnoreCase))
        {
            _metricsChart.SetMetrics(null);
            _output.Text = $"Generated {simulation.Summary.TotalCustomers:N0} customers using seed {seed?.ToString(CultureInfo.InvariantCulture) ?? "(random)"}.{Environment.NewLine}" +
                           $"Steady-state queue formulas are unavailable because the sampled system is unstable.{Environment.NewLine}{Environment.NewLine}{report}";
        }
    }

    private Settings CreateGeneratedSettings()
    {
        string model = SelectedModel();
        bool generalArrival = model.StartsWith("G/G", StringComparison.Ordinal);
        bool generalService = model.Contains("/G/", StringComparison.Ordinal);
        return new Settings
        {
            Model = model.StartsWith("G/G", StringComparison.Ordinal) ? "GG"
                : model.StartsWith("M/G", StringComparison.Ordinal) ? "MG" : "MM",
            Servers = (int)_servers.Value,
            Customers = (int)_customers.Value,
            ArrivalRate = (double)_arrivalRate.Value,
            ServiceRate = (double)_serviceRate.Value,
            ArrivalDist = generalArrival ? ArrivalKind() : "M",
            ServiceDist = generalService ? ServiceKind() : "M",
            ArrivalMin = (double)_arrivalMin.Value,
            ArrivalMax = (double)_arrivalMax.Value,
            ArrivalMean = ArrivalMean(),
            ArrivalStd = (double)_arrivalStd.Value,
            ServiceMin = (double)_serviceMin.Value,
            ServiceMax = (double)_serviceMax.Value,
            ServiceMean = ServiceMean(),
            ServiceStd = (double)_serviceStd.Value
        };
    }

    private Settings CreateCsvSettings(CalculatorCsvData data)
    {
        string model = SelectedModel();
        double arrivalStd = Math.Sqrt(data.ArrivalVariance);
        double serviceStd = Math.Sqrt(data.ServiceVariance);
        return new Settings
        {
            Model = model.StartsWith("G/G", StringComparison.Ordinal) ? "GG"
                : model.StartsWith("M/G", StringComparison.Ordinal) ? "MG" : "MM",
            Servers = model.EndsWith("/2", StringComparison.Ordinal) ? 2 : 1,
            Customers = data.Count,
            ArrivalRate = 1 / data.MeanGap,
            ServiceRate = 1 / data.MeanService,
            ArrivalDist = "N",
            ServiceDist = "N",
            ArrivalMean = data.MeanGap,
            ArrivalStd = arrivalStd,
            ServiceMean = data.MeanService,
            ServiceStd = serviceStd
        };
    }

    private void ShowEvents(RunResult result)
    {
        _eventPanel.Visible = true;
        _arrivalChart.SetData("Customer interarrival-time frequency", result.Customers.Skip(1).Select(c => (double)c.InterArrival).ToArray());
        _serviceChart.SetData("Customer service-time frequency", result.Customers.Select(c => (double)c.Service).ToArray());
        _queueChart.SetData(result.Queue);
        _gantt.SetData(result.Segments, result.Servers, result.Span);
        _customerGrid.Columns.Clear();
        string[] columns = { "Customer", "Arrival", "Wait", "Service start", "Service", "Departure", "System time", "Server" };
        foreach (string column in columns) _customerGrid.Columns.Add(column, column);
        _customerGrid.Rows.Clear();
        foreach (Customer customer in result.Customers)
            _customerGrid.Rows.Add(customer.Id, customer.Arrival, customer.Wait, customer.Start,
                customer.Service, customer.End, customer.Turnaround, customer.LastServer + 1);
    }

    private string SelectedModel() => _model.SelectedItem?.ToString() ?? "M/M/1";
    private string ArrivalKind() => _arrivalDistribution.SelectedIndex switch { 0 => "M", 1 => "D", 2 => "U", 3 => "N", _ => "E" };
    private string ServiceKind() => _serviceDistribution.SelectedIndex switch { 0 => "M", 1 => "D", 2 => "U", 3 => "N", _ => "E" };
    private double ArrivalMean() => _arrivalDistribution.SelectedIndex switch
    {
        0 => 1 / (double)_arrivalRate.Value,
        1 => (double)_arrivalGeometricMean.Value,
        2 => ((double)_arrivalMin.Value + (double)_arrivalMax.Value) / 2,
        3 => (double)_arrivalMean.Value,
        _ => (double)_arrivalErlangMean.Value
    };
    private double ServiceMean() => _serviceDistribution.SelectedIndex switch
    {
        0 => 1 / (double)_serviceRate.Value,
        1 => (double)_serviceGeometricMean.Value,
        2 => ((double)_serviceMin.Value + (double)_serviceMax.Value) / 2,
        3 => (double)_serviceMean.Value,
        _ => (double)_serviceErlangMean.Value
    };

    private string FormatResult(CalculatorResult result) =>
        $"Model: {result.Model}\nServers: {result.Servers}\nArrival rate λ: {result.Lambda:F4} per minute\nService rate μ: {result.Mu:F4} per minute (per server)\nTraffic intensity ρ: {result.Rho:F4}\nUtilization: {result.Rho:P2}\nIdle share: {result.Idle:P2}\nLq (average queue length): {result.Lq:F4}\nWq (average queue wait): {result.Wq:F4} minutes\nW (average time in system): {result.W:F4} minutes\nL (average number in system): {result.L:F4}\n\nFormula note: {result.FormulaNote}";

    private static string FormatSimulation(RunResult result)
    {
        RunSummary s = result.Summary;
        return $"Customer event simulation: arrivals {s.TotalCustomers:N0}, departures {s.TotalCustomers:N0}, servers {result.Servers}, simulated utilization {s.SystemUtilization:P2}\n" +
               $"Average waiting {s.AvgWait:F2} min, average system time {s.AvgTurnaround:F2} min, average queue length {s.AvgQueueLength:F2}.";
    }

    private static QueueMetrics ToMetrics(CalculatorResult result) => new()
    {
        Name = result.Model,
        Lambda = result.Lambda,
        Mu = result.Mu,
        Rho = result.Rho,
        IdleProbability = result.Idle,
        Lq = result.Lq,
        Wq = result.Wq,
        W = result.W,
        L = result.L,
        Extras = Array.Empty<(string, double)>()
    };

    private static double Variance(IReadOnlyList<double> values)
    {
        if (values.Count < 2) return 0;
        double mean = values.Average();
        return values.Sum(value => (value - mean) * (value - mean)) / (values.Count - 1);
    }

    private static decimal Clamp(NumericUpDown control, decimal value) =>
        Math.Min(control.Maximum, Math.Max(control.Minimum, value));

    private static ComboBox Combo(params string[] values)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        combo.Items.AddRange(values.Cast<object>().ToArray());
        combo.SelectedIndex = 0;
        return combo;
    }

    private static NumericUpDown Number(decimal min, decimal max, decimal value, int places) => new()
    {
        Minimum = min,
        Maximum = max,
        Value = value,
        DecimalPlaces = places,
        Increment = places == 0 ? 1 : 0.1m,
        Width = 180,
        ThousandsSeparator = true
    };

    private static Label Heading(string title, string subtitle) => new()
    {
        Text = title + "\n" + subtitle,
        AutoSize = true,
        Font = new Font("Segoe UI", 13, FontStyle.Bold),
        ForeColor = Color.FromArgb(17, 39, 68),
        Margin = new Padding(0, 0, 0, 18)
    };

    private static Panel Card() => new()
    {
        Width = 1100,
        MinimumSize = new Size(500, 0),
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        BackColor = Color.White,
        Padding = new Padding(20),
        Margin = new Padding(0, 0, 0, 16)
    };

    private static Control AddRow(Control parent, string label, Control input)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Dock = DockStyle.Top, Padding = new Padding(0, 5, 0, 5) };
        row.Controls.Add(new Label { Text = label, Width = 310, Height = 30, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(31, 44, 59) });
        row.Controls.Add(input);
        parent.Controls.Add(row);
        return row;
    }

    private static void AddParameterRow(Control parent, string label, Control input,
        List<(Control Row, NumericUpDown[] Inputs)> rows, params NumericUpDown[] numericInputs)
    {
        Control row = AddRow(parent, label, input);
        rows.Add((row, numericInputs));
    }

    private static Control Pair(Control first, Control second)
    {
        var pair = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        pair.Controls.Add(first);
        pair.Controls.Add(second);
        return pair;
    }

    private static Control Section(string title, Control content)
    {
        var panel = new Panel { Width = 1000, Height = content is DataGridView ? 300 : 285, BackColor = Color.White, Margin = new Padding(0, 8, 0, 8) };
        panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 30, Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold), ForeColor = Color.FromArgb(17, 39, 68) });
        content.Dock = DockStyle.Fill;
        panel.Controls.Add(content);
        return panel;
    }

    private static DataGridView Grid() => new()
    {
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
        BackgroundColor = Color.White,
        RowHeadersVisible = false,
        Height = 260,
        Width = 1000
    };
}
