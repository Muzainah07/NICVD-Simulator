# Single-Server Queueing Model Selector (C# console program)

## 1. What it does
Reads the arrival and service times of 130 patients from a CSV file, tests which distribution the
inter-arrival times and the service times follow (chi-square goodness-of-fit), uses the result to
choose M/M/1, M/G/1 or G/G/1, checks that the queue is stable (rho < 1), and then calculates rho,
idle time, Lq, Wq, W and L. Every step is printed with the numbers substituted in.

## 2. How to run
1. Install the .NET SDK (version 10; or change TargetFramework in QueueingModel.csproj to match yours).
   Check with:  dotnet --version
2. Open a terminal in this folder (the one containing QueueingModel.csproj).
3. Run:  dotnet run
   It reads data/patients_130.csv automatically - nothing to type.
   (Another file:  dotnet run -- data/other_file.csv)

## 3. Data (data/)
- patients_130.csv ............ the 130 patients the program reads
                                (columns: No, Name, Arrival (min), Service Start (min), Service End (min))
- Patient_Schedule_130.xlsx ... the Excel file the CSV was made from
Minutes are counted from 6:00 AM. First arrival 6:15 AM (minute 15), doctor starts 8:15 AM (minute 135),
OPD closes 1:00 PM (minute 420). 64 patients are already waiting when the doctor starts.
Column headings are found by name: they must contain "arrival", "start" and "end" together with "(min)".

## 4. Steps the program follows
STEP 1  Read the data. Inter-arrival = arrival(i) - arrival(i-1) (patient 1 has none -> 129 values).
        Service time = service end - service start (130 values).
STEP 2  Mean and sample variance (n-1). lambda = 1/mean inter-arrival, mu = 1/mean service, rho = lambda/mu.
STEP 3  Chi-square test of each list against Exponential, Geometric, Uniform, Normal and Erlang.
        expected = n * (F(upper) - F(lower)); chi-square = sum (O-E)^2/E; df = bins - 1 - parameters.
        FITS when chi-square <= critical value (alpha = 0.05). Bins with expected < 5 are merged.
        Whole-number data use bin edges 0.5, 1.5, 2.5 ... A distribution with df < 1 is "not testable".
        Geometric = the whole-minute version of Exponential (P(X=k) = p(1-p)^(k-1), p = 1/mean).
        It is only tested for whole-number data without zeros, and it counts as "M" (memoryless).
        Best fit = highest p-value among the distributions that fit.
STEP 4  Decision: both M -> M/M/1;  only arrivals M -> M/G/1;  anything else -> G/G/1.
STEP 5  Stability check (rho < 1), then the formulas:
  M/M/1: idle = 1-rho; Lq = rho^2/(1-rho); Wq = Lq/lambda; W = Wq + 1/mu; L = lambda*W
  M/G/1: sigma^2 = (max-min)^2/12; Lq = lambda^2*sigma^2/(2(1-rho)); rest as above
  G/G/1: Ca^2 = var(arrival)/(1/lambda)^2; Cs^2 = var(service)/(1/mu)^2;
         Lq = rho^2(1+Cs^2)(Ca^2+rho^2 Cs^2)/(2(1-rho)(1+rho^2 Cs^2)); rest as above

## 5. Result on patients_130.csv
lambda 0.4558, mu 0.4906, rho 0.9292 (stable, but very busy).
Inter-arrival times: Geometric fits (chi-square 0.6491, df 4, p 0.957).
Service times:       Geometric fits (chi-square 2.7024, df 3, p 0.440).
Both are M  ->  M/M/1.
Idle 0.0708, Lq 12.1936, Wq 26.7504 min, W 28.7889 min, L 13.1228.
These chi-square values match the "M-M-1 Check" sheet in the Excel file.
The average wait seen in the data is 119.8 min, much higher than the formula's 26.75 min, because 64
patients are already waiting when the doctor starts at 8:15 (the formulas describe the steady state).

## 6. Limitations
- Only Exponential, Geometric, Uniform, Normal and Erlang are tested. "G" means "not Exponential-type".
- The given M/G/1 formula has no rho^2 term; the standard Pollaczek-Khinchine formula is
  Lq = (lambda^2*sigma^2 + rho^2)/(2(1-rho)). See the note in src/QueueModels.cs.
- Non-Exponential arrivals with Exponential service (G/M/1) are run as G/G/1.
- Observed waiting includes the queue that builds before the doctor starts; the formulas do not.

## 7. Source files (src/)
Program.cs (the 5 steps) | ConsoleIO.cs (printing) | DataLoader.cs (CSV) | Statistics.cs (mean, variance)
Distributions.cs (the distributions) | ChiSquareTest.cs (the test) | DistributionAnalysis.cs (best fit)
ModelSelector.cs (M/M/1, M/G/1, G/G/1 decision) | QueueModels.cs (formulas) | SpecialFunctions.cs (critical values)
