# InventoryHub

InventoryHub is a full-stack .NET foundation with a Blazor WebAssembly client and an ASP.NET Core Minimal API server. This repository currently contains the solution structure, local development configuration, and default project templates only. Inventory features and client-to-API integration are not implemented yet.

## Solution contents

| Project | Type | Role |
| --- | --- | --- |
| `ClientApp` | Blazor WebAssembly | Browser client |
| `ServerApp` | ASP.NET Core Web API (Minimal APIs) | HTTP API |
| `FullStackSolution.slnx` | .NET solution | Contains both projects |

```text
InventoryHub/
├── ClientApp/                 Blazor WebAssembly application
├── ServerApp/                 ASP.NET Core Minimal API
├── docs/                      Project documentation
├── FullStackSolution.slnx     Solution containing both projects
├── README.md
└── .gitignore
```

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)

## Local development URLs

The applications use fixed local ports so they can run side by side.

| Application | HTTP | HTTPS |
| --- | --- | --- |
| ClientApp | http://localhost:5201 | https://localhost:7201 |
| ServerApp | http://localhost:5200 | https://localhost:7200 |

HTTPS requires a trusted development certificate:

```powershell
dotnet dev-certs https --trust
```

More detail is in [docs/local-development.md](docs/local-development.md).

## Build

```powershell
dotnet build FullStackSolution.slnx
```

Each project can also be built on its own:

```powershell
dotnet build ClientApp/ClientApp.csproj
dotnet build ServerApp/ServerApp.csproj
```

## Run

Start each application in a separate terminal from the repository root.

ClientApp:

```powershell
dotnet run --project ClientApp --launch-profile https
```

Then open https://localhost:7201.

ServerApp:

```powershell
dotnet run --project ServerApp --launch-profile https
```

The template weather endpoint is available at https://localhost:7200/weatherforecast.

HTTP-only profiles are also available: `--launch-profile http`.

## Current scope

- Independent ClientApp and ServerApp projects
- Shared solution file
- Predictable local URLs
- Default template pages and sample API endpoint

Inventory management, persistence, and ClientApp-to-ServerApp API calls will be added in later stages.
