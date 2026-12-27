# InventoryHub

InventoryHub is a full-stack .NET application with a Blazor WebAssembly client and an ASP.NET Core Minimal API server. The client loads product data from the server API and displays it on a responsive inventory dashboard.

## Solution contents

| Project | Type | Role |
| --- | --- | --- |
| `ClientApp` | Blazor WebAssembly | Browser client |
| `ServerApp` | ASP.NET Core Web API (Minimal APIs) | HTTP API |
| `InventoryHub.Shared` | Class library | Shared product and category models |
| `FullStackSolution.slnx` | .NET solution | Contains the projects |

```text
InventoryHub/
├── ClientApp/                 Blazor WebAssembly application
├── ServerApp/                 ASP.NET Core Minimal API
├── InventoryHub.Shared/       Shared product and category models
├── docs/                      Project documentation
├── FullStackSolution.slnx     Solution containing the projects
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

The product list is available at https://localhost:7200/api/productlist. See [docs/01-Backend-API.md](docs/01-Backend-API.md).

With both applications running, open https://localhost:7201 or https://localhost:7201/fetchproducts to view the inventory dashboard. See [docs/02-Frontend-Integration.md](docs/02-Frontend-Integration.md), [docs/03-Integration-Debugging.md](docs/03-Integration-Debugging.md), [docs/04-JSON-Structures.md](docs/04-JSON-Structures.md), [docs/05-Frontend-Optimization.md](docs/05-Frontend-Optimization.md), [docs/06-Backend-Optimization.md](docs/06-Backend-Optimization.md), [docs/07-Dashboard.md](docs/07-Dashboard.md), and [docs/07-Final-Testing.md](docs/07-Final-Testing.md).

HTTP-only profiles are also available: `--launch-profile http`. Use matching profiles when running the applications together. ClientApp calls `https://localhost:7200` from the HTTPS profile and `http://localhost:5200` from the HTTP profile. In Development, ServerApp keeps the HTTP product endpoint available even when the HTTPS profile is used.

## Current scope

- Independent ClientApp and ServerApp projects
- Shared solution file
- Predictable local URLs
- In-memory `GET /api/productlist` endpoint
- CORS for the configured ClientApp development origins
- Responsive inventory dashboard at `/` and `/fetchproducts`
- Nested category objects in the product JSON response
- Cached product retrieval through `ProductService`
- Server-side `IMemoryCache` for successful product responses
- Shared product and category models

Persistence and additional product operations will be added in later stages.
