# Local development

InventoryHub is split into two independently runnable applications. Each project keeps its own launch profile so local URLs stay stable across machines.

## Prerequisites

- .NET 11 SDK
- A trusted ASP.NET Core HTTPS development certificate (`dotnet dev-certs https --trust`)

## Local URLs

| Application | Project | HTTP | HTTPS |
| --- | --- | --- | --- |
| Client | `ClientApp` | http://localhost:5201 | https://localhost:7201 |
| Server | `ServerApp` | http://localhost:5200 | https://localhost:7200 |

These URLs are defined in:

- `ClientApp/Properties/launchSettings.json`
- `ServerApp/Properties/launchSettings.json`

## Run independently

From the repository root:

```powershell
dotnet run --project ClientApp --launch-profile https
```

```powershell
dotnet run --project ServerApp --launch-profile https
```

To use HTTP only:

```powershell
dotnet run --project ClientApp --launch-profile http
dotnet run --project ServerApp --launch-profile http
```

Use matching profiles when running both applications together. From the HTTP ClientApp origin, the dashboard calls `http://localhost:5200`. From the HTTPS ClientApp origin, it calls `https://localhost:7200`. In Development, ServerApp does not redirect HTTP API requests to HTTPS, so the HTTP endpoint stays available when the HTTPS profile is also listening.

The ServerApp product endpoint is available at http://localhost:5200/api/productlist and https://localhost:7200/api/productlist.

## Build

```powershell
dotnet build FullStackSolution.slnx
dotnet build ClientApp/ClientApp.csproj
dotnet build ServerApp/ServerApp.csproj
```

To load the inventory dashboard in the browser, start both applications with matching launch profiles and open https://localhost:7201, http://localhost:5201, or `/fetchproducts`. ClientApp reads the API base URLs from `ClientApp/wwwroot/appsettings.json`. Project documentation for peer review is in `README.md`, `REFLECTION.md`, and `submission/Submission.md`.
