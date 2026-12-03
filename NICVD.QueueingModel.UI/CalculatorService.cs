
using QueueingModel;
using QueueSim.Logic;

namespace NICVD.QueueingModel.UI;

internal sealed record CalculatorCsvData(
    double MeanGap, double MeanService, double ArrivalCv, double ServiceCv,
    int Count, double ArrivalVariance, double ServiceVariance,
    double ServiceRangeVariance, IReadOnlyList<Customer> Customers);

internal sealed record CalculatorResult(
    string Model, int Servers, double Lambda, double Mu,
    double Rho, double Idle, double Lq, double Wq,
    double W, double L, string FormulaNote);

internal static class CalculatorService
{
    public static List<Customer> GenerateCustomers(
        Settings settings,
        int customerCount,
        int arrivalShape,
        int serviceShape,
        int? seed)
    {
        if (customerCount < 1)
            throw new ArgumentOutOfRangeException(nameof(customerCount), "Generate at least one customer.");

        string arrivalKind = ModelInfo.ArrivalKind(settings);
        string serviceKind = ModelInfo.ServiceKind(settings);
        ValidateDistribution(settings, arrivalKind, true, arrivalShape);
        ValidateDistribution(settings, serviceKind, false, serviceShape);

        var random = seed.HasValue ? new Random(seed.Value) : new Random();
        double NextRandom() => Math.Clamp(random.NextDouble(), 1e-6, 0.999999);
        var customers = new List<Customer>(customerCount);
        int arrivalTime = 0;

        for (int i = 1; i <= customerCount; i++)
        {
            double arrivalRandom = NextRandom();
            int interArrival = i == 1
                ? 0
                : DrawTime(settings, arrivalKind, true, arrivalRandom, arrivalShape, random);
            arrivalTime = checked(arrivalTime + interArrival);

            double serviceRandom = NextRandom();
            int serviceTime = DrawTime(settings, serviceKind, false, serviceRandom, serviceShape, random);
            customers.Add(new Customer
            {
                Id = i,
                RanArrival = arrivalRandom,
                InterArrival = interArrival,
                Arrival = arrivalTime,
                RanService = serviceRandom,
                Service = serviceTime
            });
        }

        return customers;
    }

    private static void ValidateDistribution(Settings settings, string kind, bool arrival, int shape)
    {
        string name = arrival ? "Arrival" : "Service";
        double rate = arrival ? settings.ArrivalRate : settings.ServiceRate;
        double minimum = arrival ? settings.ArrivalMin : settings.ServiceMin;
        double maximum = arrival ? settings.ArrivalMax : settings.ServiceMax;
        double mean = arrival ? settings.ArrivalMean : settings.ServiceMean;
        double standardDeviation = arrival ? settings.ArrivalStd : settings.ServiceStd;

        if (kind == "M" && (!(rate > 0) || !double.IsFinite(rate)))
            throw new ArgumentException($"{name} rate must be a finite value greater than zero.");
        if (kind == "D" && (!(mean >= 1) || !double.IsFinite(mean)))
            throw new ArgumentException($"{name} geometric mean must be at least one.");
        if (kind == "U" &&
            (!(minimum >= 0) || !(maximum > 0) || maximum < minimum ||
             !double.IsFinite(minimum) || !double.IsFinite(maximum)))
            throw new ArgumentException($"{name} uniform bounds must be finite, non-negative, and maximum must be greater than or equal to minimum.");
        if (kind == "N" &&
            (!(mean > 0) || !(standardDeviation >= 0) ||
             !double.IsFinite(mean) || !double.IsFinite(standardDeviation)))
            throw new ArgumentException($"{name} normal mean must be positive and standard deviation must be non-negative.");
        if (kind == "E" &&
            (!(mean > 0) || !double.IsFinite(mean) || shape < 1))
            throw new ArgumentException($"{name} Erlang mean must be positive and shape must be at least one.");
        if (kind is not ("M" or "D" or "U" or "N" or "E"))
            throw new ArgumentException($"{name} distribution is not supported.");
    }

    private static int DrawTime(
        Settings settings,
        string kind,
        bool arrival,
        double randomNumber,
        int shape,
        Random random)
    {
        double mean = arrival ? settings.ArrivalMean : settings.ServiceMean;
        double sample = kind switch
        {
            "M" => -(arrival ? 1 / settings.ArrivalRate : 1 / settings.ServiceRate) *
                   Math.Log(randomNumber),
            "D" => Geometric(mean, randomNumber),
            "U" => (arrival ? settings.ArrivalMin : settings.ServiceMin) +
                   ((arrival ? settings.ArrivalMax : settings.ServiceMax) -
                    (arrival ? settings.ArrivalMin : settings.ServiceMin)) * randomNumber,
            "N" => mean + (arrival ? settings.ArrivalStd : settings.ServiceStd) *
                   NormalMath.InverseCdf(randomNumber),
            "E" => Erlang(mean, shape, random),
            _ => throw new ArgumentException("Unsupported distribution.")
        };

        if (!double.IsFinite(sample) || sample > int.MaxValue - 1)
            throw new InvalidOperationException("Generated times exceed the supported simulation range.");

        return arrival
            ? Math.Max(0, (int)Math.Floor(sample + 0.5))
            : Math.Max(1, (int)Math.Ceiling(sample));
    }

    private static double Geometric(double mean, double randomNumber)
    {
        if (mean <= 1)
            return 1;
        double successProbability = 1 / mean;
        return Math.Ceiling(Math.Log(1 - randomNumber) / Math.Log(1 - successProbability));
    }

    private static double Erlang(double mean, int shape, Random random)
    {
        double sum = 0;
        for (int i = 0; i < shape; i++)
            sum -= Math.Log(Math.Clamp(random.NextDouble(), 1e-6, 0.999999));
        return mean * sum / shape;
    }

    public static CalculatorResult Calculate(
        string model,
        double meanGap,
        double meanService,
        double arrivalCv,
        double serviceCv,
        double? arrivalVarianceOverride = null,
        double? serviceVarianceOverride = null,
        double? serviceRangeVarianceOverride = null)
    {
        if (meanGap <= 0 || meanService <= 0)
            throw new ArgumentException(
                "Mean inter-arrival and service times must be greater than zero.");

        if (arrivalCv < 0 || serviceCv < 0)
            throw new ArgumentException(
                "Coefficients of variation cannot be negative.");

        double lambda = 1.0 / meanGap;
        double mu = 1.0 / meanService;

        int servers = model.EndsWith("/2", StringComparison.Ordinal) ? 2 : 1;
        double rho = lambda / (servers * mu);

        if (rho >= 1)
            throw new InvalidOperationException(
                $"The system is unstable (ρ = {rho:F4}).");

        double lq;
        string note;

        switch (model)
        {
            case "M/M/1":
                var mm1 = QueueModels.MM1(lambda, mu);
                lq = mm1.Lq;
                note = "Existing project M/M/1 formula.";
                break;

            case "M/G/1":
                var mg1 = QueueModels.MG1(
                    lambda, mu,
                    serviceRangeVarianceOverride ??
                    Math.Pow(serviceCv * meanService, 2));

                lq = mg1.Lq;
                note = "Existing project M/G/1 formula.";
                break;

            case "G/G/1":
                var gg1 = QueueModels.GG1(
                    lambda, mu,
                    arrivalVarianceOverride ??
                    Math.Pow(arrivalCv * meanGap, 2),
                    serviceVarianceOverride ??
                    Math.Pow(serviceCv * meanService, 2));

                lq = gg1.Lq;
                note = "Existing project G/G/1 formula.";
                break;

            case "M/M/2":
                lq = MmCQueueLength(lambda, mu, 2);
                note = "Erlang-C M/M/2 formula.";
                break;

            case "M/G/2":
                lq = AllenCunneen(
                    lambda, mu, 2, 1.0, serviceCv * serviceCv);
                note = "Allen-Cunneen approximation.";
                break;

            case "G/G/2":
                lq = AllenCunneen(
                    lambda, mu, 2,
                    arrivalCv * arrivalCv,
                    serviceCv * serviceCv);
                note = "Allen-Cunneen approximation.";
                break;

            default:
                throw new ArgumentException(
                    "Select one of the six supported models.");
        }

        double wq = lq / lambda;
        double w = wq + meanService;

        return new CalculatorResult(
            model, servers, lambda, mu, rho, 1 - rho,
            lq, wq, w, lambda * w, note);
    }

    private static double MmCQueueLength(
        double lambda, double mu, int c)
    {
        double a = lambda / mu;
        double rho = lambda / (c * mu);

        double sum = 0;
        double term = 1;

        for (int n = 0; n < c; n++)
        {
            if (n > 0)
                term *= a / n;

            sum += term;
        }

        double tail = Math.Pow(a, c) /
                      (Factorial(c) * (1 - rho));

        double p0 = 1 / (sum + tail);

        return p0 * Math.Pow(a, c) * rho /
               (Factorial(c) * Math.Pow(1 - rho, 2));
    }

    private static double AllenCunneen(
        double lambda, double mu, int c,
        double ca2, double cs2)
    {
        double rho = lambda / (c * mu);
        double exponent = Math.Sqrt(2.0 * (c + 1)) - 1.0;

        double wq = ((ca2 + cs2) / 2.0) *
                    Math.Pow(rho, exponent) /
                    (c * (1 - rho)) * (1.0 / mu);

        return lambda * wq;
    }

    private static double Factorial(int n)
    {
        double value = 1;

        for (int i = 2; i <= n; i++)
            value *= i;

        return value;
    }

    public static CalculatorCsvData ReadCsv(string path)
    {
        return ReadCsv(DataLoader.ReadCsv(path));
    }

    public static CalculatorCsvData ReadCsvContent(string csvContent)
    {
        return ReadCsv(DataLoader.ReadCsv(new StringReader(csvContent)));
    }

    private static CalculatorCsvData ReadCsv(
        (string[] Headers, List<string[]> Rows) data)
    {
        var (headers, rows) = data;
        int arrival = Find(headers, "arrival");
        int start = Find(headers, "start");
        int end = Find(headers, "end");

        var patients = DataLoader.BuildRecords(
            rows, arrival, start, end);

        if (patients.Count < 2)
            throw new InvalidDataException(
                "At least two patient records are required.");

        var gaps = patients.Skip(1)
            .Select((p, i) => p.Arrival - patients[i].Arrival)
            .ToList();

        var services = patients.Select(p => p.ServiceTime).ToList();

        double meanGap = gaps.Average();
        double meanService = services.Average();

        double arrivalVariance = Variance(gaps);
        double serviceVariance = Variance(services);

        double rangeVariance =
            Math.Pow(services.Max() - services.Min(), 2) / 12.0;
        var simulationCustomers = patients.Select((patient, index) =>
        {
            int arrivalTime = ToSimulationTime(patient.Arrival, allowZero: true);
            int serviceTime = ToSimulationTime(patient.ServiceTime, allowZero: false);
            int previousArrival = index == 0
                ? 0
                : ToSimulationTime(patients[index - 1].Arrival, allowZero: true);
            return new Customer
            {
                Id = index + 1,
                Arrival = arrivalTime,
                InterArrival = arrivalTime - previousArrival,
                Service = serviceTime
            };
        }).ToList();

        return new CalculatorCsvData(
            meanGap, meanService,
            Cv(gaps, meanGap), Cv(services, meanService),
            patients.Count, arrivalVariance,
            serviceVariance, rangeVariance, simulationCustomers);
    }

    private static int Find(string[] headers, string term)
    {
        int index = Array.FindIndex(
            headers,
            h => h.Contains(term,
                StringComparison.OrdinalIgnoreCase));

        return index >= 0
            ? index
            : throw new InvalidDataException(
                $"CSV must contain a column with '{term}' in its heading.");
    }

    private static double Variance(IReadOnlyList<double> values)
    {
        if (values.Count < 2)
            return 0;

        double mean = values.Average();

        return values.Sum(x => (x - mean) * (x - mean))
               / (values.Count - 1);
    }

    private static double Cv(
        IReadOnlyList<double> values, double mean)
    {
        return mean == 0 ? 0 : Math.Sqrt(Variance(values)) / mean;
    }

    private static int ToSimulationTime(double value, bool allowZero)
    {
        if (!double.IsFinite(value) || value < 0 || value > int.MaxValue)
            throw new InvalidDataException("CSV times must be finite, non-negative values within the supported range.");
        int time = (int)Math.Round(value, MidpointRounding.AwayFromZero);
        if (!allowZero && time < 1)
            throw new InvalidDataException("CSV service durations must be at least one whole minute for simulation.");
        return time;
    }
}
