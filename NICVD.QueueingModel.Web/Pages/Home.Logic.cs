using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using NICVD.QueueingModel.UI;
using NICVD.QueueingModel.Web.Components;
using QueueSim.Logic;
using QueueingModel;

namespace NICVD.QueueingModel.Web.Pages;

public partial class Home
{
    private static readonly string[] CalculatorModels =
        { "M/M/1", "M/G/1", "G/G/1", "M/M/2", "M/G/2", "G/G/2" };
    private static readonly string[] DistributionNames =
        { "Exponential", "Geometric", "Uniform", "Normal", "Erlang" };

    private string _activeTab = "Home";
    private bool _mobileNavOpen;
    private string _statusMessage = "";
    private string _statusKind = "";
    private string _analysisFileName = "patients_130.csv";
    private DashboardSnapshot? _analysisData;
    private string _analysisModel = "M/M/1";
    private string _arrivalFitName = "";
    private string _serviceFitName = "";

    private string _calculatorInput = "Manual parameters";
    private string _calculatorModel = "M/M/1";
    private double _calcGap = 2.2;
    private double _calcService = 2;
    private double _calcArrivalCv = 1;
    private double _calcServiceCv = 1;
    private int _calcCustomers = 100;
    private int _calcServers = 1;
    private string _calcArrivalDistribution = "M";
    private string _calcServiceDistribution = "M";
    private double _calcArrivalRate = .4558;
    private double _calcArrivalGeometricMean = 3;
    private double _calcArrivalMin = 1;
    private double _calcArrivalMax = 5;
    private double _calcArrivalMean = 3;
    private double _calcArrivalStd = 1;
    private double _calcArrivalErlangMean = 3;
    private int _calcArrivalShape = 2;
    private double _calcServiceRate = .4906;
    private double _calcServiceGeometricMean = 2;
    private double _calcServiceMin = 1;
    private double _calcServiceMax = 5;
    private double _calcServiceMean = 2;
    private double _calcServiceStd = .5;
    private double _calcServiceErlangMean = 2;
    private int _calcServiceShape = 2;
    private string _calcSeed = "";
    private CalculatorCsvData? _calculatorCsv;
    private CalculatorResult? _calculatorResult;
    private RunResult? _calculatorSimulation;
    private QueueMetrics? _calculatorMetrics;
    private string _calculatorStatus = "";
    private string _calculatorStatusKind = "";
    private string _calculatorReport = "";

    private string _simModel = "MM";
    private int _simServers = 2;
    private int _simCustomers = 30;
    private double _simServerStart;
    private string _simArrivalDistribution = "U";
    private string _simServiceDistribution = "N";
    private double _simArrivalRate = .4558;
    private double _simArrivalMin = 1;
    private double _simArrivalMax = 5;
    private double _simArrivalMean = 3;
    private double _simArrivalStd = 1;
    private double _simServiceRate = .4906;
    private double _simServiceMin = 1;
    private double _simServiceMax = 5;
    private double _simServiceMean = 2;
    private double _simServiceStd = .5;
    private bool _simPriority;
    private bool _simPreemptive;
    private string SimulatorPrioritySelection
    {
        get => _simPriority ? "true" : "false";
        set => _simPriority = bool.Parse(value);
    }

    private string SimulatorPreemptiveSelection
    {
        get => _simPreemptive ? "true" : "false";
        set => _simPreemptive = bool.Parse(value);
    }

    private bool _simRunning;
    private bool _simHasRun;
    private string _simRunStatus = "";
    private string _simRunStatusKind = "";
    private RunResult? _simResult;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            using Stream stream = typeof(Home).Assembly.GetManifestResourceStream("NICVD.QueueingModel.Web.patients_130.csv")
                ?? throw new FileNotFoundException("The bundled sample patient CSV was not found.");
            using var reader = new StreamReader(stream);
            string csv = await reader.ReadToEndAsync();
            LoadAnalysisCsv(csv, _analysisFileName);
        }
        catch (Exception ex)
        {
            SetStatus($"The included patient data could not be loaded: {ex.Message}", "error");
        }
    }

    private void Navigate(string page)
    {
        _activeTab = page;
        _mobileNavOpen = false;
        ClearStatus();
    }

    private void ToggleMobileNav() => _mobileNavOpen = !_mobileNavOpen;

    private async Task LoadAnalysisFile(InputFileChangeEventArgs args)
    {
        try
        {
            string content = await ReadCsv(args.File);
            LoadAnalysisCsv(content, args.File.Name);
        }
        catch (Exception ex)
        {
            SetStatus($"CSV could not be loaded: {ex.Message}", "error");
        }
    }

    private void LoadAnalysisCsv(string content, string fileName)
    {
        DashboardSnapshot snapshot = QueueingAnalysisService.LoadCsv(content, fileName);
        _analysisData = snapshot;
        _analysisFileName = fileName;
        _analysisModel = ModelName(snapshot.Decision.Model);
        _arrivalFitName = PreferredFitName(snapshot.ArrivalAnalysis);
        _serviceFitName = PreferredFitName(snapshot.ServiceAnalysis);
        SetStatus($"Loaded {snapshot.Patients.Count:N0} patient records from {fileName}.", "success");
    }

    private static string PreferredFitName(VariableAnalysis analysis) =>
        analysis.Accepted?.Distribution.Name
        ?? analysis.Closest?.Distribution.Name
        ?? analysis.Fits.FirstOrDefault()?.Distribution.Name
        ?? "";

    private async Task LoadCalculatorFile(InputFileChangeEventArgs args)
    {
        try
        {
            _calculatorCsv = CalculatorService.ReadCsvContent(await ReadCsv(args.File));
            _calcGap = _calculatorCsv.MeanGap;
            _calcService = _calculatorCsv.MeanService;
            _calcArrivalCv = _calculatorCsv.ArrivalCv;
            _calcServiceCv = _calculatorCsv.ServiceCv;
            _calculatorStatus = $"Loaded {_calculatorCsv.Count:N0} patient records.";
            _calculatorStatusKind = "success";
        }
        catch (Exception ex)
        {
            _calculatorCsv = null;
            _calculatorStatus = $"CSV could not be loaded: {ex.Message}";
            _calculatorStatusKind = "error";
        }
    }

    private static async Task<string> ReadCsv(IBrowserFile file)
    {
        const long maximumSize = 20 * 1024 * 1024;
        await using Stream stream = file.OpenReadStream(maximumSize);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    private ModelType SelectedAnalysisModel => _analysisModel switch
    {
        "M/G/1" => ModelType.MG1,
        "G/G/1" => ModelType.GG1,
        _ => ModelType.MM1
    };

    private QueueMetrics? AnalysisMetrics =>
        _analysisData is not null &&
        _analysisData.Metrics.TryGetValue(SelectedAnalysisModel, out QueueMetrics? metrics)
            ? metrics
            : null;

    private FitResult? ArrivalFit => SelectedFit(_analysisData?.ArrivalAnalysis, _arrivalFitName);
    private FitResult? ServiceFit => SelectedFit(_analysisData?.ServiceAnalysis, _serviceFitName);

    private static FitResult? SelectedFit(VariableAnalysis? analysis, string name) =>
        analysis?.Fits.FirstOrDefault(fit => fit.Distribution.Name == name)
        ?? analysis?.Accepted
        ?? analysis?.Closest;

    private IEnumerable<IReadOnlyList<string>> FitTableRows()
    {
        if (_analysisData is null)
            yield break;

        foreach (VariableAnalysis analysis in new[] { _analysisData.ArrivalAnalysis, _analysisData.ServiceAnalysis })
        {
            if (analysis.Fits.Count == 0)
            {
                yield return new[]
                {
                    analysis.Label, "—", "No test performed", "—", "—", "—", "—", "—",
                    F(_analysisData.Alpha), "—", "—", "Deterministic / no distribution test"
                };
                continue;
            }

            foreach (FitResult fit in analysis.Fits)
            {
                string decision = !fit.Testable ? "Not testable (df < 1)" : fit.Fits ? "Fits" : "Does not fit";
                foreach (FitBin bin in fit.Bins)
                {
                    yield return new[]
                    {
                        analysis.Label, fit.Distribution.Name, $"{Bound(bin.Lower)} – {Bound(bin.Upper)}",
                        bin.Observed.ToString(CultureInfo.InvariantCulture), F(bin.Expected), F(bin.Contribution),
                        fit.Testable ? F(fit.Statistic) : "—",
                        fit.DegreesOfFreedom.ToString(CultureInfo.InvariantCulture), F(fit.Alpha),
                        fit.Testable ? F(fit.CriticalValue) : "—",
                        fit.Testable ? F(fit.PValue, 6) : "—", decision
                    };
                }
            }
        }
    }

    private IReadOnlyList<string> PatientColumns =>
        _analysisData?.PatientTable.Columns.Cast<DataColumn>().Select(column => column.ColumnName).ToArray()
        ?? Array.Empty<string>();

    private IReadOnlyList<IReadOnlyList<string>> PatientRows =>
        _analysisData?.PatientTable.Rows.Cast<DataRow>()
            .Select(row => (IReadOnlyList<string>)row.ItemArray.Select(value => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "").ToArray())
            .ToArray()
        ?? Array.Empty<IReadOnlyList<string>>();

    private IReadOnlyList<string> CalculatorMetricLabels =>
        new[] { "Utilization ρ", "Idle share", "Average queue Lq", "Queue wait Wq", "Time in system W", "Average system L" };

    private IReadOnlyList<ChartPoint> AnalysisMetricPoints => AnalysisMetrics is { } metrics
        ? new[]
        {
            new ChartPoint(1, metrics.Rho * 100), new ChartPoint(2, metrics.Lq),
            new ChartPoint(3, metrics.Wq), new ChartPoint(4, metrics.W), new ChartPoint(5, metrics.L)
        }
        : Array.Empty<ChartPoint>();

    private string AnalysisCalculationDetails
    {
        get
        {
            if (_analysisData is null)
                return "";
            if (AnalysisMetrics is not { } metrics)
                return $"ρ = λ / μ = {F(1 / _analysisData.ArrivalStats.Mean)} / {F(1 / _analysisData.ServiceStats.Mean)} ≥ 1\nThe existing queueing code treats this system as unstable; steady-state queue metrics are not calculated.";

            string common =
                $"n(arrivals) = {_analysisData.ArrivalStats.Count}, mean inter-arrival = {F(_analysisData.ArrivalStats.Mean)}, sample variance = {F(_analysisData.ArrivalStats.Variance)}\n" +
                $"n(service) = {_analysisData.ServiceStats.Count}, mean service = {F(_analysisData.ServiceStats.Mean)}, sample variance = {F(_analysisData.ServiceStats.Variance)}\n" +
                $"λ = 1 / mean inter-arrival = {F(metrics.Lambda)} per min; μ = 1 / mean service = {F(metrics.Mu)} per min; ρ = λ / μ = {F(metrics.Rho)}\n";
            string detail = SelectedAnalysisModel switch
            {
                ModelType.MM1 => $"M/M/1: idle = 1 − ρ = {F(metrics.IdleProbability)}; Lq = ρ² / (1 − ρ) = {F(metrics.Lq)}",
                ModelType.MG1 => $"M/G/1: σ² = (max service − min service)² / 12 = {F(metrics.Extras[0].Value)}; Lq = λ²σ² / (2(1 − ρ)) = {F(metrics.Lq)}",
                _ => $"G/G/1: Ca² = {F(metrics.Extras[0].Value)}; Cs² = {F(metrics.Extras[1].Value)}; Lq uses the existing G/G/1 formula = {F(metrics.Lq)}"
            };
            return common + detail + $"\nWq = Lq / λ = {F(metrics.Wq)} min; W = Wq + 1/μ = {F(metrics.W)} min; L = λW = {F(metrics.L)}";
        }
    }

    private string AnalysisSelectionSummary => _analysisData is null
        ? ""
        : $"Existing analysis selects {ModelName(_analysisData.Decision.Model)} ({_analysisData.Decision.Rule}). Arrival: {_analysisData.ArrivalAnalysis.Verdict}. Service: {_analysisData.ServiceAnalysis.Verdict}. " +
          "For whole-minute times with values of at least 1, the analysis also tests the Geometric distribution, the discrete memoryless counterpart of Exponential. If Geometric fits, this application classifies it as M for model selection. This is a modeling assumption, not proof that the underlying continuous-time distribution is exactly Exponential.";

    private IReadOnlyList<string> AnalysisMetricValues => AnalysisMetrics is { } metrics
        ? new[] { F(metrics.Rho), F(metrics.Lq), F(metrics.Wq) + " min", F(metrics.W) + " min", F(metrics.L) }
        : new[] { "N/A", "N/A", "N/A", "N/A", "N/A" };

    private void CalculatorSettingsChanged()
    {
        _calculatorCsv = _calculatorInput == "Manual parameters" ? null : _calculatorCsv;
        _calculatorStatus = "";
        _calculatorResult = null;
        _calculatorSimulation = null;
        _calculatorMetrics = null;
        if (_calculatorInput == "Random data generation")
            _calcServers = _calculatorModel.EndsWith("/2", StringComparison.Ordinal) ? 2 : 1;
    }

    private void OnCalculatorModelChanged()
    {
        if (_calculatorInput == "Random data generation")
            _calcServers = _calculatorModel.EndsWith("/2", StringComparison.Ordinal) ? 2 : 1;
        _calculatorResult = null;
        _calculatorSimulation = null;
        _calculatorMetrics = null;
    }

    private void OnCalculatorInputChanged()
    {
        _calculatorResult = null;
        _calculatorSimulation = null;
        _calculatorMetrics = null;
        _calculatorStatus = "";
        if (_calculatorInput == "Random data generation")
            _calcServers = _calculatorModel.EndsWith("/2", StringComparison.Ordinal) ? 2 : 1;
    }

    private async Task CalculateQueue()
    {
        _calculatorStatus = "";
        _calculatorStatusKind = "";
        _calculatorReport = "";
        _calculatorResult = null;
        _calculatorSimulation = null;
        _calculatorMetrics = null;
        try
        {
            if (_calculatorInput == "Manual parameters")
            {
                _calculatorResult = CalculatorService.Calculate(
                    _calculatorModel, _calcGap, _calcService, _calcArrivalCv, _calcServiceCv);
                _calculatorMetrics = ToMetrics(_calculatorResult);
                _calculatorStatus = "Queueing formulas calculated with the existing C# model.";
            }
            else if (_calculatorInput == "Upload CSV")
            {
                CalculatorCsvData data = _calculatorCsv
                    ?? throw new InvalidOperationException("Upload a CSV with arrival, start and end columns first.");
                _calculatorResult = CalculatorService.Calculate(
                    _calculatorModel, data.MeanGap, data.MeanService, data.ArrivalCv, data.ServiceCv,
                    data.ArrivalVariance, data.ServiceVariance, data.ServiceRangeVariance);
                _calculatorSimulation = Simulator.Run(CreateCsvSettings(data), data.Customers.ToList());
                _calculatorMetrics = ToMetrics(_calculatorResult);
                _calculatorReport = CalculatorSimulationReport(_calculatorSimulation);
                _calculatorStatus = $"Calculated from {data.Count:N0} uploaded customer records.";
            }
            else
            {
                int? seed = null;
                if (!string.IsNullOrWhiteSpace(_calcSeed))
                {
                    if (!int.TryParse(_calcSeed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedSeed))
                        throw new ArgumentException("Random seed must be a whole integer.");
                    seed = parsedSeed;
                }

                Settings settings = CreateGeneratedSettings();
                List<Customer> generated = CalculatorService.GenerateCustomers(
                    settings, _calcCustomers, _calcArrivalShape, _calcServiceShape, seed);
                _calculatorSimulation = Simulator.Run(settings, generated);
                _calculatorReport = CalculatorSimulationReport(_calculatorSimulation);

                IReadOnlyList<double> gaps = _calculatorSimulation.Customers.Skip(1)
                    .Select(customer => (double)customer.InterArrival).ToArray();
                IReadOnlyList<double> services = _calculatorSimulation.Customers
                    .Select(customer => (double)customer.Service).ToArray();
                double meanGap = gaps.Count > 0 && gaps.Average() > 0
                    ? gaps.Average()
                    : ModelInfo.MeanGap(settings);
                double meanService = services.Average();
                if (meanService <= 0)
                    throw new InvalidOperationException("Generated service-time sample has no positive mean.");
                double arrivalVariance = Variance(gaps);
                double serviceVariance = Variance(services);
                double arrivalCv = arrivalVariance <= 0 ? 0 : Math.Sqrt(arrivalVariance) / meanGap;
                double serviceCv = serviceVariance <= 0 ? 0 : Math.Sqrt(serviceVariance) / meanService;
                double? rangeVariance = ModelInfo.ServiceKind(settings) == "U"
                    ? Math.Pow(_calcServiceMax - _calcServiceMin, 2) / 12
                    : serviceVariance;

                try
                {
                    _calculatorResult = CalculatorService.Calculate(
                        _calculatorModel, meanGap, meanService, arrivalCv, serviceCv,
                        arrivalVariance, serviceVariance, rangeVariance);
                    _calculatorMetrics = ToMetrics(_calculatorResult);
                    _calculatorStatus = $"Generated {_calculatorSimulation.Summary.TotalCustomers:N0} customers using seed {seed?.ToString(CultureInfo.InvariantCulture) ?? "(random)"}; queue formulas calculated.";
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("unstable", StringComparison.OrdinalIgnoreCase))
                {
                    _calculatorStatus = $"Generated {_calculatorSimulation.Summary.TotalCustomers:N0} customers using seed {seed?.ToString(CultureInfo.InvariantCulture) ?? "(random)"}; steady-state queue formulas are unavailable because the sampled system is unstable.";
                    _calculatorStatusKind = "warning";
                }
            }
            if (string.IsNullOrEmpty(_calculatorStatusKind))
                _calculatorStatusKind = "success";
        }
        catch (Exception ex)
        {
            _calculatorStatus = ex.Message;
            _calculatorStatusKind = "error";
        }

        await Task.CompletedTask;
    }

    private Settings CreateGeneratedSettings()
    {
        bool generalArrival = _calculatorModel.StartsWith("G/G", StringComparison.Ordinal);
        bool generalService = _calculatorModel.Contains("/G/", StringComparison.Ordinal);
        return new Settings
        {
            Model = _calculatorModel.StartsWith("G/G", StringComparison.Ordinal) ? "GG"
                : _calculatorModel.StartsWith("M/G", StringComparison.Ordinal) ? "MG" : "MM",
            Servers = _calcServers,
            Customers = _calcCustomers,
            ArrivalRate = _calcArrivalRate,
            ServiceRate = _calcServiceRate,
            ArrivalDist = generalArrival ? _calcArrivalDistribution : "M",
            ServiceDist = generalService ? _calcServiceDistribution : "M",
            ArrivalMin = _calcArrivalMin,
            ArrivalMax = _calcArrivalMax,
            ArrivalMean = CalculatorArrivalMean(),
            ArrivalStd = _calcArrivalStd,
            ServiceMin = _calcServiceMin,
            ServiceMax = _calcServiceMax,
            ServiceMean = CalculatorServiceMean(),
            ServiceStd = _calcServiceStd
        };
    }

    private Settings CreateCsvSettings(CalculatorCsvData data)
    {
        bool isTwoServer = _calculatorModel.EndsWith("/2", StringComparison.Ordinal);
        return new Settings
        {
            Model = _calculatorModel.StartsWith("G/G", StringComparison.Ordinal) ? "GG"
                : _calculatorModel.StartsWith("M/G", StringComparison.Ordinal) ? "MG" : "MM",
            Servers = isTwoServer ? 2 : 1,
            Customers = data.Count,
            ArrivalRate = 1 / data.MeanGap,
            ServiceRate = 1 / data.MeanService,
            ArrivalDist = "N",
            ServiceDist = "N",
            ArrivalMean = data.MeanGap,
            ArrivalStd = Math.Sqrt(data.ArrivalVariance),
            ServiceMean = data.MeanService,
            ServiceStd = Math.Sqrt(data.ServiceVariance)
        };
    }

    private double CalculatorArrivalMean() => _calcArrivalDistribution switch
    {
        "M" => 1 / _calcArrivalRate,
        "D" => _calcArrivalGeometricMean,
        "U" => (_calcArrivalMin + _calcArrivalMax) / 2,
        "N" => _calcArrivalMean,
        _ => _calcArrivalErlangMean
    };

    private double CalculatorServiceMean() => _calcServiceDistribution switch
    {
        "M" => 1 / _calcServiceRate,
        "D" => _calcServiceGeometricMean,
        "U" => (_calcServiceMin + _calcServiceMax) / 2,
        "N" => _calcServiceMean,
        _ => _calcServiceErlangMean
    };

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

    private static string CalculatorSimulationReport(RunResult result)
    {
        RunSummary summary = result.Summary;
        return $"Event simulation: {summary.TotalCustomers:N0} arrivals and departures · {result.Servers} servers · utilization {summary.SystemUtilization:P2}\n" +
               $"Average wait {summary.AvgWait:F2} min · average time in system {summary.AvgTurnaround:F2} min · average queue length {summary.AvgQueueLength:F2}.";
    }

    private IReadOnlyList<ChartPoint> CalculatorMetricsPoints => _calculatorMetrics is { } metrics
        ? new[]
        {
            new ChartPoint(1, metrics.Rho * 100), new ChartPoint(2, metrics.Lq),
            new ChartPoint(3, metrics.Wq), new ChartPoint(4, metrics.W), new ChartPoint(5, metrics.L)
        }
        : Array.Empty<ChartPoint>();

    private IReadOnlyList<ChartPoint> CalculatorArrivalHistogram =>
        _calculatorSimulation is null ? Array.Empty<ChartPoint>()
            : Histogram(_calculatorSimulation.Customers.Skip(1).Select(customer => (double)customer.InterArrival).ToArray());

    private IReadOnlyList<ChartPoint> CalculatorServiceHistogram =>
        _calculatorSimulation is null ? Array.Empty<ChartPoint>()
            : Histogram(_calculatorSimulation.Customers.Select(customer => (double)customer.Service).ToArray());

    private IReadOnlyList<ChartPoint> CalculatorQueuePoints =>
        _calculatorSimulation?.Queue.Select(point => new ChartPoint(point[0], point[1])).ToArray()
        ?? Array.Empty<ChartPoint>();

    private IReadOnlyList<IReadOnlyList<string>> CalculatorCustomerRows =>
        _calculatorSimulation?.Customers.Select(customer => (IReadOnlyList<string>)new[]
        {
            customer.Id.ToString(CultureInfo.InvariantCulture), customer.Arrival.ToString(CultureInfo.InvariantCulture),
            customer.Wait.ToString(CultureInfo.InvariantCulture), customer.Start.ToString(CultureInfo.InvariantCulture),
            customer.Service.ToString(CultureInfo.InvariantCulture), customer.End.ToString(CultureInfo.InvariantCulture),
            customer.Turnaround.ToString(CultureInfo.InvariantCulture), (customer.LastServer + 1).ToString(CultureInfo.InvariantCulture)
        }).ToArray() ?? Array.Empty<IReadOnlyList<string>>();

    private IReadOnlyList<ChartPoint> SimulatorQueuePoints =>
        _simResult?.Queue.Select(point => new ChartPoint(point[0], point[1])).ToArray()
        ?? Array.Empty<ChartPoint>();

    private IReadOnlyList<ChartPoint> SimulatorArrivals => EventSeries(departures: false);
    private IReadOnlyList<ChartPoint> SimulatorDepartures => EventSeries(departures: true);

    private IReadOnlyList<ChartPoint> SimulatorUtilization =>
        _simResult?.ServerRows.Select((row, index) => new ChartPoint(index + 1, row.Utilization * 100)).ToArray()
        ?? Array.Empty<ChartPoint>();

    private IReadOnlyList<ChartPoint> SimulatorArrivalHistogram =>
        _simResult is null ? Array.Empty<ChartPoint>()
            : Histogram(_simResult.Customers.Skip(1).Select(customer => (double)customer.InterArrival).ToArray());

    private IReadOnlyList<ChartPoint> SimulatorServiceHistogram =>
        _simResult is null ? Array.Empty<ChartPoint>()
            : Histogram(_simResult.Customers.Select(customer => (double)customer.Service).ToArray());

    private IReadOnlyList<ChartPoint> SimulatorArrivalByCustomer =>
        _simResult?.Customers.Select(customer => new ChartPoint(customer.Id, customer.Arrival)).ToArray()
        ?? Array.Empty<ChartPoint>();

    private IReadOnlyList<ChartPoint> SimulatorWaitByCustomer =>
        _simResult?.Customers.Select(customer => new ChartPoint(customer.Id, customer.Wait)).ToArray()
        ?? Array.Empty<ChartPoint>();

    private IReadOnlyList<ChartPoint> SimulatorTurnaroundByCustomer =>
        _simResult?.Customers.Select(customer => new ChartPoint(customer.Id, customer.Turnaround)).ToArray()
        ?? Array.Empty<ChartPoint>();

    private IReadOnlyList<ChartPoint> SimulatorSweep =>
        _simResult?.Sweep.Select(point => new ChartPoint(point.Servers, point.Wait)).ToArray()
        ?? Array.Empty<ChartPoint>();

    private IReadOnlyList<IReadOnlyList<string>> SimulatorCustomerRows =>
        _simResult?.Customers.Select(customer => (IReadOnlyList<string>)new[]
        {
            customer.Id.ToString(CultureInfo.InvariantCulture), F(customer.RanArrival), customer.InterArrival.ToString(CultureInfo.InvariantCulture),
            customer.Arrival.ToString(CultureInfo.InvariantCulture), F(customer.RanService), customer.Service.ToString(CultureInfo.InvariantCulture),
            customer.Start.ToString(CultureInfo.InvariantCulture), customer.End.ToString(CultureInfo.InvariantCulture),
            customer.Wait.ToString(CultureInfo.InvariantCulture), customer.Turnaround.ToString(CultureInfo.InvariantCulture),
            customer.Response.ToString(CultureInfo.InvariantCulture), _simPriority ? customer.Priority.ToString(CultureInfo.InvariantCulture) : "—",
            string.Join(", ", customer.ServersUsed.Select(server => (server + 1).ToString(CultureInfo.InvariantCulture)))
        }).ToArray() ?? Array.Empty<IReadOnlyList<string>>();

    private IReadOnlyList<IReadOnlyList<string>> SimulatorSegmentRows =>
        _simResult?.Segments.Select(segment => (IReadOnlyList<string>)new[]
        {
            segment.Id.ToString(CultureInfo.InvariantCulture), (segment.Server + 1).ToString(CultureInfo.InvariantCulture),
            segment.Start.ToString(CultureInfo.InvariantCulture), segment.End.ToString(CultureInfo.InvariantCulture),
            (segment.End - segment.Start).ToString(CultureInfo.InvariantCulture)
        }).ToArray() ?? Array.Empty<IReadOnlyList<string>>();

    private IReadOnlyList<IReadOnlyList<string>> SimulatorServerRows
    {
        get
        {
            if (_simResult is null)
                return Array.Empty<IReadOnlyList<string>>();
            var rows = _simResult.ServerRows.Select((row, index) => (IReadOnlyList<string>)ServerValues((index + 1).ToString(CultureInfo.InvariantCulture), row)).ToList();
            rows.Add(ServerValues("All", _simResult.Total));
            return rows;
        }
    }

    private IReadOnlyList<IReadOnlyList<string>> SimulatorSweepRows =>
        _simResult?.Sweep.Select(point => (IReadOnlyList<string>)new[]
        {
            point.Servers.ToString(CultureInfo.InvariantCulture), F(point.Wait), F(point.Utilization)
        }).ToArray() ?? Array.Empty<IReadOnlyList<string>>();

    private IReadOnlyList<IReadOnlyList<string>> SimulatorPoissonRows =>
        _simResult?.PoissonTable?.Select(row => (IReadOnlyList<string>)new[]
        {
            row.X.ToString(CultureInfo.InvariantCulture), F(row.P), F(row.Cumulative), F(row.Lookup)
        }).ToArray() ?? Array.Empty<IReadOnlyList<string>>();

    private IReadOnlyList<string> SimulatorServerColumns =>
        _simPriority
            ? new[] { "Server", "Customers served", "Priority 1", "Priority 2", "Priority 3", "Busy (min)", "Idle (min)", "Utilization" }
            : new[] { "Server", "Customers served", "Busy (min)", "Idle (min)", "Utilization" };

    private IReadOnlyList<string> CalculatorMetricValues => _calculatorMetrics is { } metrics
        ? new[] { F(metrics.Rho), F(metrics.IdleProbability), F(metrics.Lq), F(metrics.Wq) + " min", F(metrics.W) + " min", F(metrics.L) }
        : Array.Empty<string>();

    private IReadOnlyList<ChartPoint> EventSeries(bool departures)
    {
        if (_simResult is null)
            return Array.Empty<ChartPoint>();

        int cumulative = 0;
        return _simResult.Customers
            .SelectMany(customer => new[]
            {
                (Time: customer.Arrival, Arrival: 1, Departure: 0),
                (Time: customer.End, Arrival: 0, Departure: 1)
            })
            .GroupBy(item => item.Time)
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                cumulative += departures ? group.Sum(item => item.Departure) : group.Sum(item => item.Arrival);
                return new ChartPoint(group.Key, cumulative);
            }).ToArray();
    }

    private static IReadOnlyList<ChartPoint> Histogram(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
            return Array.Empty<ChartPoint>();

        double minimum = values.Min();
        double maximum = values.Max();
        int binCount = Math.Clamp((int)Math.Ceiling(Math.Sqrt(values.Count)), 1, 24);
        double range = maximum - minimum;
        double binWidth = range > 0 ? range / binCount : 1;
        var counts = new int[binCount];
        foreach (double value in values)
        {
            int index = range > 0 ? (int)((value - minimum) / binWidth) : 0;
            counts[Math.Clamp(index, 0, binCount - 1)]++;
        }
        return counts.Select((count, index) => new ChartPoint(minimum + index * binWidth, count)).ToArray();
    }

    private Settings CreateSimulatorSettings()
    {
        string arrivalKind = _simModel == "GG" ? _simArrivalDistribution : "M";
        string serviceKind = _simModel == "MM" ? "M" : _simServiceDistribution;
        return new Settings
        {
            Model = _simModel,
            Servers = _simServers,
            Customers = _simCustomers,
            ServerStart = _simServerStart,
            ArrivalDist = arrivalKind,
            ServiceDist = serviceKind,
            ArrivalRate = _simArrivalRate,
            ServiceRate = _simServiceRate,
            ArrivalMin = _simArrivalMin,
            ArrivalMax = _simArrivalMax,
            ArrivalMean = arrivalKind == "U" ? (_simArrivalMin + _simArrivalMax) / 2 : _simArrivalMean,
            ArrivalStd = _simArrivalStd,
            ServiceMin = _simServiceMin,
            ServiceMax = _simServiceMax,
            ServiceMean = serviceKind == "U" ? (_simServiceMin + _simServiceMax) / 2 : _simServiceMean,
            ServiceStd = _simServiceStd,
            Priority = _simPriority,
            Preemptive = _simPriority && _simPreemptive
        };
    }

    private IReadOnlyList<string> SimulatorErrors => Validator.Check(CreateSimulatorSettings());

    private Preview? SimulatorPreview =>
        SimulatorErrors.Count == 0 ? Simulator.GetPreview(CreateSimulatorSettings()) : null;

    private void SimulatorSettingsChanged()
    {
        if (_simHasRun)
        {
            _simRunStatus = "Settings changed; run the simulation again to refresh the results.";
            _simRunStatusKind = "warning";
        }
    }

    private void SimulatorModelChanged()
    {
        if (!_simPriority)
            _simPreemptive = false;
        SimulatorSettingsChanged();
    }

    private async Task RunSimulation()
    {
        _simRunning = true;
        _simRunStatus = "Running the C# simulation engine...";
        _simRunStatusKind = "";
        await Task.Yield();

        try
        {
            Settings settings = CreateSimulatorSettings();
            List<string> errors = Validator.Check(settings);
            if (errors.Count > 0)
                throw new ArgumentException(string.Join(" ", errors));

            _simResult = Simulator.Run(settings);
            _simHasRun = true;
            _simRunStatus = $"Showing original-engine results for {_simResult.Summary.TotalCustomers:N0} customers.";
            _simRunStatusKind = "success";
        }
        catch (Exception ex)
        {
            _simRunStatus = $"Simulation did not complete: {ex.Message}";
            _simRunStatusKind = "error";
        }
        finally
        {
            _simRunning = false;
        }
    }

    private string SimulatorStability => SimulatorPreview?.Stability switch
    {
        "ok" => "Stable",
        "warn" => "High utilization",
        "bad" => "Unstable",
        _ => "Correct the highlighted configuration to see a model check."
    };

    private string SimulatorStabilityClass => SimulatorPreview?.Stability switch
    {
        "ok" => "stable",
        "warn" => "warning",
        "bad" => "error",
        _ => ""
    };

    private string SimulatorSummary
    {
        get
        {
            if (_simResult is null)
                return "";
            RunSummary summary = _simResult.Summary;
            Preview preview = Simulator.GetPreview(CreateSimulatorSettings());
            return $"Customers: {summary.TotalCustomers:N0} · Arrivals: {summary.TotalCustomers:N0} · Departures: {summary.TotalCustomers:N0} · Servers: {_simResult.Servers}\n" +
                   $"Arrival rate: {preview.ArrivalRate:F4}/min · Service rate: {preview.ServiceRate:F4}/min/server · Average wait: {summary.AvgWait:F2} min · Average time in system: {summary.AvgTurnaround:F2} min\n" +
                   $"Average queue length: {summary.AvgQueueLength:F2} · Server utilization: {summary.SystemUtilization:P2} · Total server idle time: {_simResult.Total.Idle:F2} min\n" +
                   $"Peak queue: {summary.PeakQueue} · Customers who waited: {summary.CustomersWaited:N0} ({summary.PercentWaited:F1}%) · Last departure: {_simResult.Span} min";
        }
    }

    private IReadOnlyList<string> RecommendationText => _simResult?.Recommendations
        .Select(advice => $"{advice.Title}\n{advice.Text}").ToArray() ?? Array.Empty<string>();

    private static string[] ServerValues(string server, ServerRow row)
    {
        var values = new List<string> { server, row.Served.ToString(CultureInfo.InvariantCulture) };
        if (row.Priority1 + row.Priority2 + row.Priority3 > 0)
            values.AddRange(new[] { row.Priority1, row.Priority2, row.Priority3 }.Select(value => value.ToString(CultureInfo.InvariantCulture)));
        values.AddRange(new[] { row.Busy.ToString(CultureInfo.InvariantCulture), F(row.Idle), F(row.Utilization) });
        return values.ToArray();
    }

    private static double Variance(IReadOnlyList<double> values)
    {
        if (values.Count < 2)
            return 0;
        double mean = values.Average();
        return values.Sum(value => (value - mean) * (value - mean)) / (values.Count - 1);
    }

    private static string ModelName(ModelType model) => model switch
    {
        ModelType.MG1 => "M/G/1",
        ModelType.GG1 => "G/G/1",
        _ => "M/M/1"
    };

    private static string Bound(double value) =>
        double.IsNegativeInfinity(value) ? "−∞" :
        double.IsPositiveInfinity(value) ? "+∞" :
        F(value);

    private static string F(double value, int decimals = 4) =>
        double.IsFinite(value) ? value.ToString($"F{decimals}", CultureInfo.InvariantCulture) : "—";

    private void SetStatus(string message, string kind)
    {
        _statusMessage = message;
        _statusKind = kind;
    }

    private void ClearStatus()
    {
        _statusMessage = "";
        _statusKind = "";
    }
}
