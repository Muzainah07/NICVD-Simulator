# NICVD Queueing Model and Simulator (Integrated C# Application)

## Run

Requirements: Windows and the .NET 10 SDK.

From this folder, run:

```powershell
dotnet run --project .\NICVD.QueueingModel.UI\NICVD.QueueingModel.UI.csproj
```

The Windows Forms application opens with the original NICVD OPD landing page. Use the left navigation:

- **Analysis** — the existing analysis and distribution-fitting implementation.
- **Calculator** — choose M/M/1, M/G/1, G/G/1, M/M/2, M/G/2 or G/G/2; load a compatible CSV or enter mean inter-arrival/service times and coefficients of variation.
- **Simulator** — run the original C# simulator engine with configurable arrivals, service distributions, server count, FIFO/priority scheduling and preemption. Results include customer rows, service segments, Gantt chart, queue-length chart, server statistics, server-count comparison, Poisson lookup table and recommendations.

## Website

The separate responsive Blazor WebAssembly application reuses the C# analysis,
calculator, and simulation code and can be deployed as static files to Vercel.
See [README-WEB.md](README-WEB.md) for local run and deployment instructions.
The desktop application remains independent and continues to run with the
command above.

## CSV format for Calculator

The CSV must have a header row containing columns whose names include `arrival`, `start`, and `end` (for example `Arrival (min)`, `Service Start (min)`, `Service End (min)`). Values must be numeric and arrivals must be in ascending order. The same `patients_130.csv` supplied with the original project is included.

## Formula notes

- M/M/1, M/G/1 and G/G/1 reuse the original QueueingModel project's formulas exactly. In particular, the existing M/G/1 implementation intentionally uses its supplied formula `Lq = λ²σ² / (2(1−ρ))`; it has not been silently replaced.
- M/M/2 uses the Erlang-C steady-state formula.
- M/G/2 and G/G/2 use the Allen–Cunneen multi-server approximation, and the Calculator labels these results as approximations.
- The Simulator uses the original scheduling, distribution, statistics and recommendation logic. The original HTML/JavaScript presentation was not carried into the integrated application; the interface is implemented in C# Windows Forms.
- There is no arbitrary 150-customer cap in the Simulator. It processes the customer count requested (subject to available memory/time and the integer-based model representation).

## Project layout

- `src/` — original queueing analysis and formulas, shared by the desktop and web builds.
- `NICVD.QueueingModel.Core/` — portable class library for the original analysis formulas.
- `NICVD.QueueingModel.Web/` — responsive Blazor WebAssembly site and browser visualizations.
- `NICVD.QueueingModel.UI/Program.cs` — original Windows Forms shell and landing/Analysis screens, with navigation to the added modules.
- `NICVD.QueueingModel.UI/Calculator*.cs` — Calculator UI and calculations.
- `NICVD.QueueingModel.UI/SimulatorLogic/` — original simulator C# logic.
- `NICVD.QueueingModel.UI/SimulatorControl.cs`, `SimulationCharts.cs` — C# simulator interface and visualizations.

No JavaScript or Java source is used by the integrated application.
