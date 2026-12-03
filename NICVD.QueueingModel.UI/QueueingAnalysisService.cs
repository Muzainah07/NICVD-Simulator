using System.Data;
using QueueingModel;

namespace NICVD.QueueingModel.UI;

internal sealed class DashboardSnapshot
{
    public required string SourcePath { get; init; }
    public required DataTable PatientTable { get; init; }
    public required IReadOnlyList<PatientRecord> Patients { get; init; }
    public required IReadOnlyList<double> InterArrivals { get; init; }
    public required IReadOnlyList<double> ServiceTimes { get; init; }
    public required SampleStats ArrivalStats { get; init; }
    public required SampleStats ServiceStats { get; init; }
    public required VariableAnalysis ArrivalAnalysis { get; init; }
    public required VariableAnalysis ServiceAnalysis { get; init; }
    public required ModelDecision Decision { get; init; }
    public required IReadOnlyDictionary<ModelType, QueueMetrics> Metrics { get; init; }
    public required double Alpha { get; init; }
}

internal static class QueueingAnalysisService
{
    private const double SignificanceLevel = 0.05;

    public static DashboardSnapshot Load(string csvPath)
    {
        return LoadData(Path.GetFullPath(csvPath), DataLoader.ReadCsv(csvPath));
    }

    public static DashboardSnapshot LoadCsv(string csvContent, string sourceName)
    {
        return LoadData(sourceName, DataLoader.ReadCsv(new StringReader(csvContent)));
    }

    private static DashboardSnapshot LoadData(
        string sourcePath,
        (string[] Headers, List<string[]> Rows) data)
    {
        var (headers, rows) = data;
        int arrivalColumn = FindColumn(headers, "arrival", "min");
        int startColumn = FindColumn(headers, "start", "min");
        int endColumn = FindColumn(headers, "end", "min");
        var patients = DataLoader.BuildRecords(rows, arrivalColumn, startColumn, endColumn);

        var interArrivals = new List<double>(Math.Max(0, patients.Count - 1));
        for (int i = 1; i < patients.Count; i++)
            interArrivals.Add(patients[i].Arrival - patients[i - 1].Arrival);

        var serviceTimes = patients.Select(patient => patient.ServiceTime).ToList();
        var arrivalStats = new SampleStats(interArrivals);
        var serviceStats = new SampleStats(serviceTimes);
        double lambda = 1.0 / arrivalStats.Mean;
        double mu = 1.0 / serviceStats.Mean;

        var arrivalAnalysis = DistributionAnalysis.Analyze("Inter-arrival times", interArrivals, SignificanceLevel);
        var serviceAnalysis = DistributionAnalysis.Analyze("Service times", serviceTimes, SignificanceLevel);
        var decision = ModelSelector.Decide(arrivalAnalysis, serviceAnalysis);

        var metrics = new Dictionary<ModelType, QueueMetrics>();
        if (lambda / mu < 1.0)
        {
            double serviceRangeVariance = Math.Pow(serviceStats.Max - serviceStats.Min, 2) / 12.0;
            metrics.Add(ModelType.MM1, QueueModels.MM1(lambda, mu));
            metrics.Add(ModelType.MG1, QueueModels.MG1(lambda, mu, serviceRangeVariance));
            metrics.Add(ModelType.GG1, QueueModels.GG1(lambda, mu, arrivalStats.Variance, serviceStats.Variance));
        }

        return new DashboardSnapshot
        {
            SourcePath = sourcePath,
            PatientTable = CreatePatientTable(headers, rows),
            Patients = patients,
            InterArrivals = interArrivals,
            ServiceTimes = serviceTimes,
            ArrivalStats = arrivalStats,
            ServiceStats = serviceStats,
            ArrivalAnalysis = arrivalAnalysis,
            ServiceAnalysis = serviceAnalysis,
            Decision = decision,
            Metrics = metrics,
            Alpha = SignificanceLevel
        };
    }

    private static DataTable CreatePatientTable(string[] headers, List<string[]> rows)
    {
        var table = new DataTable("Patient records");
        foreach (string header in headers)
            table.Columns.Add(header);

        foreach (string[] row in rows)
        {
            var values = new object[headers.Length];
            for (int i = 0; i < values.Length; i++)
                values[i] = i < row.Length ? row[i] : string.Empty;
            table.Rows.Add(values);
        }

        return table;
    }

    private static int FindColumn(string[] headers, string word1, string word2)
    {
        for (int i = 0; i < headers.Length; i++)
        {
            string header = headers[i].ToLowerInvariant();
            if (header.Contains(word1) && header.Contains(word2))
                return i;
        }

        throw new InvalidDataException($"No column header contains '{word1}' and '{word2}'.");
    }
}
