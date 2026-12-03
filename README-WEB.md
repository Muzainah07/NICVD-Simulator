# NICVD Queueing Model website

The website is a static Blazor WebAssembly application. The Analysis formulas,
Calculator service, and simulator engine run as C# in the browser; it does not
need a hosted API or server-side database. The Windows Forms application remains
available as a separate project.

## Run locally

Requirements: .NET 10 SDK.

From this directory:

```powershell
dotnet run --project .\NICVD.QueueingModel.Web\NICVD.QueueingModel.Web.csproj
```

Open the local URL printed by `dotnet run`. The included
`data\patients_130.csv` is loaded automatically in Analysis. Analysis and
Calculator also accept a CSV with numeric columns whose headings contain
`arrival`, `start`, and `end`.

## Build and publish

```powershell
dotnet publish .\NICVD.QueueingModel.Web\NICVD.QueueingModel.Web.csproj -c Release -o .\publish
```

The static website is in `publish\wwwroot`. It can be served by any static host.

## Deploy to Vercel

Import this repository and set its **Root Directory** to `QueueingModel` (the
directory containing `vercel.json`). Vercel runs `vercel-build.sh`, which uses
an installed .NET SDK or installs the .NET 10 SDK before publishing the static
Blazor output. `vercel.json` points Vercel at `publish/wwwroot` and sends
application routes to the WebAssembly entry page.

The simulation runs locally in the visitor's browser. Uploaded CSV files are
read in-browser and are not sent to an application server.
