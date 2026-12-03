using System.Drawing;
using System.Globalization;
using QueueingModel;

namespace NICVD.QueueingModel.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        try
        {
            string csvPath = Path.Combine(AppContext.BaseDirectory, "data", "patients_130.csv");
            DashboardSnapshot data = QueueingAnalysisService.Load(csvPath);
            Application.Run(new DashboardForm(data));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(
                $"The OPD queueing dashboard could not load its patient data.\n\n{ex.Message}",
                "Unable to load queueing data",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}

internal sealed class DashboardForm : Form
{
    private static readonly Color Navy = Color.FromArgb(17, 39, 68);
    private static readonly Color NavyLight = Color.FromArgb(29, 58, 91);
    private static readonly Color Teal = Color.FromArgb(15, 139, 141);
    private static readonly Color TealPale = Color.FromArgb(229, 246, 245);
    private static readonly Color Canvas = Color.FromArgb(244, 247, 250);
    private static readonly Color Ink = Color.FromArgb(31, 44, 59);
    private static readonly Color Muted = Color.FromArgb(104, 119, 137);
    private static readonly Color Border = Color.FromArgb(224, 231, 238);

    private DashboardSnapshot _data;
    private readonly Panel _content = new();
    private readonly Label _fitStatus = new();
    private readonly Label _analysisSummary = new();
    private readonly Label _calculationText = new();
    private readonly Label _sourceLabel = new();
    private readonly DataGridView _fitGrid = new();
    private readonly DataGridView _patientGrid = new();
    private readonly Label[] _metricValues = new Label[5];
    private DistributionFrequencyPanel? _arrivalFrequencyChart;
    private DistributionFrequencyPanel? _serviceFrequencyChart;
    private QueueMetricsChartControl? _queueMetricsChart;
    private ComboBox? _modelSelect;

    public DashboardForm(DashboardSnapshot data)
    {
        _data = data;
        Text = "NICVD OPD Queueing Model";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 720);
        Size = new Size(1480, 980);
        BackColor = Canvas;
        Font = new Font("Segoe UI", 9.5f);

        BuildShell();
        ShowLandingPage();
    }

    private void BuildShell()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Canvas
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 248));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Padding = new Padding(18, 22, 18, 18) };
        layout.Controls.Add(sidebar, 0, 0);
        layout.Controls.Add(_content, 1, 0);
        _content.Dock = DockStyle.Fill;
        _content.BackColor = Canvas;

        var sideLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Navy
        };
        sideLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        sidebar.Controls.Add(sideLayout);

        var brand = new Button
        {
            Text = "NICVD  |  OPD",
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Navy,
            Font = new Font("Segoe UI Semibold", 14, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
        };
        brand.FlatAppearance.BorderSize = 0;
        brand.Click += (_, _) => ShowLandingPage();
        sideLayout.Controls.Add(brand, 0, 0);
        sideLayout.Controls.Add(CreateNavigationButton("Analysis", (_, _) => ShowDashboard()), 0, 1);
        sideLayout.Controls.Add(CreateNavigationButton("Calculator", (_, _) => ShowCalculator()), 0, 2);
        sideLayout.Controls.Add(CreateNavigationButton("Simulator", (_, _) => ShowSimulator()), 0, 3);

        var footer = new Label
        {
            Text = "Single-server analytics\nGroup 01",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(187, 204, 221),
            Font = new Font("Segoe UI", 9),
            TextAlign = ContentAlignment.MiddleLeft
        };
        sideLayout.Controls.Add(footer, 0, 4);
    }

    private Button CreateNavigationButton(string text, EventHandler click)
    {
        var button = new Button
        {
            Text = "   " + text,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = Navy,
            ForeColor = Color.FromArgb(230, 238, 246),
            Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 3, 0, 3)
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = NavyLight;
        button.Click += click;
        return button;
    }

    private void ShowLandingPage()
    {
        Text = "NICVD OPD Queueing Model";
        var page = CreatePage();
        var content = CreateStack(page);

        AddStackItem(content, CreateSectionHeading("Healthcare analytics", "NICVD · OUTPATIENT DEPARTMENT"));
        AddStackItem(content, CreateTitle(
            "NICVD Outpatient Department (OPD)\nQueueing Model and Simulation System",
            26));
        AddStackItem(content, CreateBody(
            "Our project focuses on modeling and simulating the Outpatient Department (OPD) of the National Institute of Cardiovascular Diseases (NICVD). We aim to analyze patient arrivals, service times, waiting times, and overall system performance using queueing theory. Our application evaluates single-server queueing models and uses the Chi-Square Goodness-of-Fit test to identify which theoretical model best represents the observed patient data.",
            15));

        var groupCard = CreateCard();
        groupCard.Height = 78;
        groupCard.Controls.Add(new Label
        {
            Text = "GROUP NUMBER     01",
            Dock = DockStyle.Fill,
            ForeColor = Teal,
            Font = new Font("Segoe UI Semibold", 14, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(18, 0, 10, 0)
        });
        AddStackItem(content, groupCard);

        AddStackItem(content, CreateTitle("Project team", 19));
        AddStackItem(content, CreateTeamGrid());
        AddStackItem(content, CreateBody(
            "Choose Queueing Model in the sidebar to explore the patient records, chi-square distribution tests and single-server model calculations.",
            10));

        SetPage(page);
    }

    private FlowLayoutPanel CreateTeamGrid()
    {
        string[] names =
        {
            "Muzainah Faisal", "Madiha Faheem", "Umaima Khan", "Omama Fatima",
            "Tehreem Fatima", "Aiman Kaleem", "Laiba Nazeer", "M. Usman Tahir Khan",
            "Muhammad Izan"
        };

        var grid = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Canvas,
            Margin = new Padding(0, 4, 0, 12),
            Padding = new Padding(0)
        };

        for (int i = 0; i < names.Length; i++)
        {
            var card = CreateCard();
            card.Size = new Size(220, 82);
            card.Margin = new Padding(0, 0, 12, 12);
            card.Controls.Add(new Label
            {
                Text = (i + 1).ToString("00", CultureInfo.InvariantCulture),
                Location = new Point(15, 14),
                Size = new Size(36, 24),
                ForeColor = Teal,
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold)
            });
            card.Controls.Add(new Label
            {
                Text = names[i],
                Location = new Point(15, 41),
                Size = new Size(192, 25),
                ForeColor = Ink,
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold)
            });
            grid.Controls.Add(card);
        }

        return grid;
    }

    private void ShowDashboard()
    {
        var page = CreatePage();
        var content = CreateStack(page);

        AddStackItem(content, CreateSectionHeading("ANALYTICS WORKSPACE", "SINGLE-SERVER QUEUEING"));
        AddStackItem(content, CreateTitle("Queueing Model Dashboard", 23));
        AddStackItem(content, CreateBody(
            "Patient records and calculations below are loaded from the project’s existing CSV data and C# model functions.",
            10));

        AddStackItem(content, BuildModelSelector());
        AddStackItem(content, BuildStatusCard());
        AddStackItem(content, BuildMetricCards());
        AddStackItem(content, BuildQueueMetricsChart());
        AddStackItem(content, BuildCalculationCard());
        AddStackItem(content, BuildChiSquareCard());
        AddStackItem(content, BuildDistributionCharts());
        AddStackItem(content, BuildPatientDataCard());

        SetPage(page);
        RenderModel();
    }

    private Control BuildModelSelector()
    {
        var card = CreateCard();
        card.Height = 88;
        card.Padding = new Padding(18, 12, 18, 12);
        card.Controls.Add(new Label
        {
            Text = "Select Queueing Model",
            Location = new Point(18, 13),
            Size = new Size(240, 24),
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold)
        });

        _modelSelect = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10.5f),
            Location = new Point(18, 39),
            Size = new Size(220, 31),
            BackColor = Color.White,
            ForeColor = Ink
        };
        _modelSelect.Items.AddRange(new object[] { "M/G/1", "G/G/1", "M/M/1" });
        _modelSelect.SelectedItem = ModelName(_data.Decision.Model);
        _modelSelect.SelectedIndexChanged += (_, _) => RenderModel();
        card.Controls.Add(_modelSelect);

        var upload = new Button
        {
            Text = "Load CSV",
            Location = new Point(258, 39),
            Size = new Size(118, 31),
            BackColor = TealPale,
            ForeColor = Navy,
            FlatStyle = FlatStyle.Flat
        };
        upload.FlatAppearance.BorderColor = Border;
        upload.Click += (_, _) => LoadAnalysisCsv();
        card.Controls.Add(upload);

        _sourceLabel.Text = $"Source: {Path.GetFileName(_data.SourcePath)}";
        _sourceLabel.Location = new Point(390, 43);
        _sourceLabel.Size = new Size(630, 24);
        _sourceLabel.ForeColor = Muted;
        _sourceLabel.AutoEllipsis = true;
        card.Controls.Add(_sourceLabel);
        card.Resize += (_, _) => _sourceLabel.Width = Math.Max(120, card.ClientSize.Width - _sourceLabel.Left - 18);
        return card;
    }

    private void LoadAnalysisCsv()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            Title = "Load patient data for analysis",
            InitialDirectory = Path.GetDirectoryName(_data.SourcePath)
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            DashboardSnapshot updated = QueueingAnalysisService.Load(dialog.FileName);
            _data = updated;
            _sourceLabel.Text = $"Source: {Path.GetFileName(_data.SourcePath)}";
            _patientGrid.DataSource = null;
            _patientGrid.DataSource = _data.PatientTable;
            _arrivalFrequencyChart?.SetAnalysis(_data.ArrivalAnalysis);
            _serviceFrequencyChart?.SetAnalysis(_data.ServiceAnalysis);
            _modelSelect!.SelectedItem = ModelName(_data.Decision.Model);
            RenderModel();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(
                this,
                ex.Message,
                "CSV could not be loaded",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private Control BuildStatusCard()
    {
        var card = CreateCard();
        card.Height = 122;
        card.Padding = new Padding(18, 13, 18, 13);

        _fitStatus.Text = "";
        _fitStatus.Location = new Point(18, 12);
        _fitStatus.Size = new Size(255, 31);
        _fitStatus.Font = new Font("Segoe UI Semibold", 13, FontStyle.Bold);
        _fitStatus.TextAlign = ContentAlignment.MiddleLeft;
        card.Controls.Add(_fitStatus);

        _analysisSummary.Text = "";
        _analysisSummary.Location = new Point(18, 48);
        _analysisSummary.Size = new Size(1050, 55);
        _analysisSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _analysisSummary.Font = new Font("Segoe UI", 9.5f);
        _analysisSummary.ForeColor = Muted;
        card.Controls.Add(_analysisSummary);
        card.Resize += (_, _) => _analysisSummary.Width = Math.Max(250, card.ClientSize.Width - 36);
        return card;
    }

    private Control BuildMetricCards()
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            WrapContents = true,
            BackColor = Canvas,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        string[] labels = { "Utilisation ρ", "Average queue Lq", "Queue wait Wq", "System time W", "Average system L" };
        for (int i = 0; i < labels.Length; i++)
        {
            var card = CreateCard();
            card.Size = new Size(194, 91);
            card.Margin = new Padding(0, 0, 12, 12);
            card.Controls.Add(new Label
            {
                Text = labels[i],
                Location = new Point(13, 12),
                Size = new Size(170, 23),
                ForeColor = Muted,
                Font = new Font("Segoe UI", 8.5f)
            });
            _metricValues[i] = new Label
            {
                Text = "—",
                Location = new Point(13, 39),
                Size = new Size(170, 35),
                ForeColor = Navy,
                Font = new Font("Segoe UI Semibold", 17, FontStyle.Bold)
            };
            card.Controls.Add(_metricValues[i]);
            row.Controls.Add(card);
        }

        return row;
    }

    private Control BuildQueueMetricsChart()
    {
        var card = CreateCard();
        card.Height = 300;
        card.Padding = new Padding(18, 14, 18, 12);
        AddCardHeading(card, "Queue performance charts", "Calculated values for the selected queueing model");

        _queueMetricsChart = new QueueMetricsChartControl
        {
            Location = new Point(18, 64),
            Size = new Size(1130, 225),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
        };
        card.Controls.Add(_queueMetricsChart);
        card.Resize += (_, _) => _queueMetricsChart.Width = Math.Max(300, card.ClientSize.Width - 36);
        _queueMetricsChart.SetMetrics(_data.Metrics.TryGetValue(
            _modelSelect?.SelectedItem is string selected ? ParseModel(selected) : _data.Decision.Model,
            out QueueMetrics? metrics) ? metrics : null);
        return card;
    }

    private Control BuildDistributionCharts()
    {
        var row = new TableLayoutPanel
        {
            Height = 430,
            MinimumSize = new Size(0, 430),
            Dock = DockStyle.Top,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Canvas,
            Margin = new Padding(0, 0, 0, 14)
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _arrivalFrequencyChart = new DistributionFrequencyPanel();
        _serviceFrequencyChart = new DistributionFrequencyPanel();
        AddDistributionChartCard(row, _arrivalFrequencyChart, "Interarrival-time frequency", "Observed and fitted expected counts by analysis bin", 0);
        AddDistributionChartCard(row, _serviceFrequencyChart, "Service-time frequency", "Observed and fitted expected counts by analysis bin", 1);
        _arrivalFrequencyChart.SetAnalysis(_data.ArrivalAnalysis);
        _serviceFrequencyChart.SetAnalysis(_data.ServiceAnalysis);
        return row;
    }

    private static void AddDistributionChartCard(
        TableLayoutPanel row,
        DistributionFrequencyPanel chart,
        string title,
        string subtitle,
        int column)
    {
        var card = CreateCard();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(column == 0 ? 0 : 7, 0, column == 0 ? 7 : 0, 0);
        card.Padding = new Padding(14, 12, 14, 12);
        AddCardHeading(card, title, subtitle);
        chart.Location = new Point(14, 64);
        chart.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        chart.Size = new Size(480, 340);
        card.Controls.Add(chart);
        card.Resize += (_, _) => chart.Size = new Size(
            Math.Max(250, card.ClientSize.Width - 28),
            Math.Max(220, card.ClientSize.Height - 78));
        row.Controls.Add(card, column, 0);
    }

    private Control BuildCalculationCard()
    {
        var card = CreateCard();
        card.Height = 212;
        card.Padding = new Padding(18, 14, 18, 12);
        AddCardHeading(card, "Model calculations", "Existing queueing formulas · time units in minutes");

        _calculationText.Location = new Point(18, 57);
        _calculationText.AutoSize = true;
        _calculationText.MaximumSize = new Size(1120, 0);
        _calculationText.Font = new Font("Consolas", 9.5f);
        _calculationText.ForeColor = Ink;
        card.Controls.Add(_calculationText);
        void ResizeCalculationCard()
        {
            _calculationText.MaximumSize = new Size(Math.Max(250, card.ClientSize.Width - 36), 0);
            card.Height = Math.Max(212, _calculationText.Bottom + 32);
        }
        card.Resize += (_, _) => ResizeCalculationCard();
        _calculationText.SizeChanged += (_, _) => card.Height = Math.Max(212, _calculationText.Bottom + 32);
        ResizeCalculationCard();
        return card;
    }

    private Control BuildChiSquareCard()
    {
        var card = CreateCard();
        card.Height = 438;
        card.Padding = new Padding(18, 14, 18, 12);
        AddCardHeading(card, "Chi-square distribution analysis", "Observed and expected counts, contribution, test statistic and decision from existing C# analysis");

        _fitGrid.Location = new Point(18, 64);
        _fitGrid.Size = new Size(1130, 350);
        _fitGrid.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _fitGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        StyleGrid(_fitGrid);
        _fitGrid.Columns.AddRange(
            TextColumn("Variable", 120),
            TextColumn("Distribution", 115),
            TextColumn("Bin", 100),
            TextColumn("Observed", 75),
            TextColumn("Expected", 85),
            TextColumn("Contribution", 90),
            TextColumn("χ²", 75),
            TextColumn("df", 45),
            TextColumn("α", 55),
            TextColumn("Critical", 75),
            TextColumn("P-value", 80),
            TextColumn("Decision", 155));
        card.Controls.Add(_fitGrid);
        card.Resize += (_, _) => _fitGrid.Width = Math.Max(300, card.ClientSize.Width - 36);
        return card;
    }

    private Control BuildPatientDataCard()
    {
        var card = CreateCard();
        card.Height = 390;
        card.Padding = new Padding(18, 14, 18, 12);
        AddCardHeading(card, "Patient records", $"Source: {Path.GetFileName(_data.SourcePath)}");

        _patientGrid.Dock = DockStyle.None;
        _patientGrid.Location = new Point(18, 64);
        _patientGrid.Size = new Size(1130, 300);
        _patientGrid.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _patientGrid.DataSource = _data.PatientTable;
        StyleGrid(_patientGrid);
        card.Controls.Add(_patientGrid);
        card.Resize += (_, _) => _patientGrid.Width = Math.Max(300, card.ClientSize.Width - 36);
        return card;
    }

    private void ShowCalculator()
    {
        SetPage(new CalculatorControl());
        Text = "NICVD OPD Queueing Model — Calculator";
    }

    private void ShowSimulator()
    {
        SetPage(new SimulatorControl());
        Text = "NICVD OPD Queueing Model — Simulator";
    }

    private void ShowComingSoon()
    {
        var page = CreatePage();
        var center = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Canvas,
            Padding = new Padding(40)
        };
        center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        center.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        page.Controls.Add(center);

        var card = CreateCard();
        card.Dock = DockStyle.Fill;
        card.Controls.Add(new Label
        {
            Text = "SIMULATOR",
            Dock = DockStyle.Top,
            Height = 32,
            ForeColor = Teal,
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        });
        card.Controls.Add(new Label
        {
            Text = "Coming Soon",
            Dock = DockStyle.Top,
            Height = 62,
            ForeColor = Navy,
            Font = new Font("Segoe UI Semibold", 27, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        });
        card.Controls.Add(new Label
        {
            Text = "The Simulator is under development by another team member.",
            Dock = DockStyle.Top,
            Height = 42,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 11),
            TextAlign = ContentAlignment.MiddleCenter
        });
        center.Controls.Add(card, 0, 1);
        SetPage(page);
    }

    private void RenderModel()
    {
        if (_modelSelect?.SelectedItem is not string selected)
            return;

        ModelType model = ParseModel(selected);
        string modelName = ModelName(model);
        bool selectedByAnalysis = _data.Decision.Model == model;

        _fitStatus.Text = selectedByAnalysis ? "Model Fits" : "Model Does Not Fit";
        _fitStatus.ForeColor = selectedByAnalysis ? Teal : Color.FromArgb(178, 73, 68);
        _fitStatus.BackColor = selectedByAnalysis ? TealPale : Color.FromArgb(252, 238, 237);
        _fitStatus.Padding = new Padding(8, 2, 8, 2);
        _fitStatus.AutoSize = false;
        _analysisSummary.Text =
            $"Existing analysis selects {_data.Decision.Model} ({_data.Decision.Rule}). " +
            $"Arrival: {_data.ArrivalAnalysis.Verdict}. Service: {_data.ServiceAnalysis.Verdict}. " +
            "This status reflects the existing selector’s result; the supplied code does not perform an independent goodness-of-fit test for each queueing model.";

        if (!_data.Metrics.TryGetValue(model, out QueueMetrics? metrics))
        {
            foreach (Label value in _metricValues)
                value.Text = "N/A";
            _calculationText.Text = $"ρ = λ / μ = {F(1.0 / _data.ArrivalStats.Mean)} / {F(1.0 / _data.ServiceStats.Mean)} ≥ 1\n" +
                                    "The existing queueing code treats this system as unstable; steady-state queue metrics are not calculated.";
            _queueMetricsChart?.SetMetrics(null);
        }
        else
        {
            _metricValues[0].Text = F(metrics.Rho);
            _metricValues[1].Text = F(metrics.Lq);
            _metricValues[2].Text = F(metrics.Wq) + " min";
            _metricValues[3].Text = F(metrics.W) + " min";
            _metricValues[4].Text = F(metrics.L);
            _calculationText.Text = BuildCalculationDetails(model, metrics);
            _queueMetricsChart?.SetMetrics(metrics);
        }

        PopulateFitGrid();
        Text = $"NICVD OPD Queueing Model — {modelName}";
    }

    private string BuildCalculationDetails(ModelType model, QueueMetrics metrics)
    {
        string common = $"n(arrivals) = {_data.ArrivalStats.Count}, mean inter-arrival = {F(_data.ArrivalStats.Mean)}, sample variance = {F(_data.ArrivalStats.Variance)}\n" +
                        $"n(service) = {_data.ServiceStats.Count}, mean service = {F(_data.ServiceStats.Mean)}, sample variance = {F(_data.ServiceStats.Variance)}\n" +
                        $"λ = 1 / mean inter-arrival = {F(metrics.Lambda)} per min; μ = 1 / mean service = {F(metrics.Mu)} per min; ρ = λ / μ = {F(metrics.Rho)}\n";

        string modelLine = model switch
        {
            ModelType.MM1 =>
                $"M/M/1: idle = 1 − ρ = {F(metrics.IdleProbability)}; Lq = ρ² / (1 − ρ) = {F(metrics.Lq)}",
            ModelType.MG1 =>
                $"M/G/1: σ² = (max service − min service)² / 12 = {F(metrics.Extras[0].Value)}; Lq = λ²σ² / (2(1 − ρ)) = {F(metrics.Lq)}",
            _ =>
                $"G/G/1: Ca² = {F(metrics.Extras[0].Value)}; Cs² = {F(metrics.Extras[1].Value)}; Lq uses the existing G/G/1 formula = {F(metrics.Lq)}"
        };

        return common + modelLine +
               $"\nWq = Lq / λ = {F(metrics.Wq)} min; W = Wq + 1/μ = {F(metrics.W)} min; L = λW = {F(metrics.L)}";
    }

    private void PopulateFitGrid()
    {
        _fitGrid.Rows.Clear();
        AddAnalysisRows(_data.ArrivalAnalysis);
        AddAnalysisRows(_data.ServiceAnalysis);
    }

    private void AddAnalysisRows(VariableAnalysis analysis)
    {
        if (analysis.Fits.Count == 0)
        {
            _fitGrid.Rows.Add(
                analysis.Label, "—", "No test performed", "—", "—", "—", "—", "—",
                F(_data.Alpha), "—", "—", "Deterministic / no distribution test");
            return;
        }

        foreach (FitResult fit in analysis.Fits)
        {
            string decision = !fit.Testable ? "Not testable (df < 1)" : fit.Fits ? "Fits" : "Does not fit";
            foreach (FitBin bin in fit.Bins)
            {
                _fitGrid.Rows.Add(
                    analysis.Label,
                    fit.Distribution.Name,
                    $"{Bound(bin.Lower)} – {Bound(bin.Upper)}",
                    bin.Observed.ToString(CultureInfo.InvariantCulture),
                    F(bin.Expected),
                    F(bin.Contribution),
                    fit.Testable ? F(fit.Statistic) : "—",
                    fit.DegreesOfFreedom.ToString(CultureInfo.InvariantCulture),
                    F(fit.Alpha),
                    fit.Testable ? F(fit.CriticalValue) : "—",
                    fit.Testable ? F(fit.PValue, 6) : "—",
                    decision);
            }
        }
    }

    private Panel CreatePage()
    {
        return new Panel { Dock = DockStyle.Fill, BackColor = Canvas, AutoScroll = true };
    }

    private static TableLayoutPanel CreateStack(Control page)
    {
        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 0,
            BackColor = Canvas,
            Padding = new Padding(26, 22, 26, 28),
            Margin = new Padding(0)
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        stack.ControlAdded += (_, _) => stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.Controls.Add(stack);
        return stack;
    }

    private static void AddStackItem(TableLayoutPanel stack, Control control)
    {
        int row = stack.RowCount++;
        control.Dock = DockStyle.Fill;
        stack.Controls.Add(control, 0, row);
    }

    private static Label CreateSectionHeading(string title, string overline)
    {
        return new Label
        {
            Text = overline + "\n" + title,
            Dock = DockStyle.Top,
            AutoSize = true,
            ForeColor = Teal,
            Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 12)
        };
    }

    private static Label CreateTitle(string text, float size)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Top,
            AutoSize = true,
            ForeColor = Navy,
            Font = new Font("Segoe UI Semibold", size, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 12)
        };
    }

    private static Label CreateBody(string text, int bottomMargin)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Top,
            AutoSize = true,
            MaximumSize = new Size(1100, 0),
            ForeColor = Muted,
            Font = new Font("Segoe UI", 10.5f),
            Margin = new Padding(0, 0, 0, bottomMargin)
        };
    }

    private static Panel CreateCard()
    {
        return new Panel
        {
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 0, 0, 14),
            Dock = DockStyle.Top
        };
    }

    private static void AddCardHeading(Control card, string title, string subtitle)
    {
        var titleLabel = new Label
        {
            Text = title,
            Location = new Point(18, 12),
            Size = new Size(900, 25),
            ForeColor = Navy,
            Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold),
            AutoEllipsis = true
        };
        var subtitleLabel = new Label
        {
            Text = subtitle,
            Location = new Point(18, 38),
            Size = new Size(1100, 20),
            ForeColor = Muted,
            Font = new Font("Segoe UI", 8.5f),
            AutoEllipsis = true
        };
        card.Controls.Add(titleLabel);
        card.Controls.Add(subtitleLabel);
        void ResizeHeadings()
        {
            int width = Math.Max(120, card.ClientSize.Width - 36);
            titleLabel.Width = width;
            subtitleLabel.Width = width;
        }
        card.Resize += (_, _) => ResizeHeadings();
        ResizeHeadings();
    }

    private static DataGridView CreateReadOnlyGrid()
    {
        var grid = new DataGridView
        {
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            GridColor = Border,
            EnableHeadersVisualStyles = false,
            AutoGenerateColumns = false
        };
        StyleGrid(grid);
        return grid;
    }

    private static void StyleGrid(DataGridView grid)
    {
        grid.ColumnHeadersDefaultCellStyle.BackColor = Navy;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        grid.ColumnHeadersHeight = 34;
        grid.DefaultCellStyle.BackColor = Color.White;
        grid.DefaultCellStyle.ForeColor = Ink;
        grid.DefaultCellStyle.SelectionBackColor = TealPale;
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.DefaultCellStyle.Font = new Font("Segoe UI", 8.5f);
        grid.RowTemplate.Height = 29;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
    }

    private static DataGridViewTextBoxColumn TextColumn(string name, int width)
    {
        return new DataGridViewTextBoxColumn
        {
            Name = name,
            HeaderText = name,
            Width = width,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
    }

    private void SetPage(Control page)
    {
        _content.SuspendLayout();
        try
        {
            page.Dock = DockStyle.Fill;
            page.Visible = true;
            _content.Controls.Clear();
            _content.Controls.Add(page);
            page.BringToFront();
        }
        finally
        {
            _content.ResumeLayout(true);
        }
    }

    private static string ModelName(ModelType model) => model switch
    {
        ModelType.MG1 => "M/G/1",
        ModelType.GG1 => "G/G/1",
        _ => "M/M/1"
    };

    private static ModelType ParseModel(string model) => model switch
    {
        "M/G/1" => ModelType.MG1,
        "G/G/1" => ModelType.GG1,
        "M/M/1" => ModelType.MM1,
        _ => throw new ArgumentOutOfRangeException(nameof(model), model, "Unsupported single-server model.")
    };

    private static string F(double value, int decimals = 4) =>
        double.IsNaN(value) ? "—" :
        double.IsPositiveInfinity(value) ? "+∞" :
        double.IsNegativeInfinity(value) ? "−∞" :
        value.ToString("F" + decimals, CultureInfo.InvariantCulture);

    private static string Bound(double value) =>
        double.IsNegativeInfinity(value) ? "−∞" :
        double.IsPositiveInfinity(value) ? "+∞" :
        F(value);
}
