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

The ServerApp product endpoint is available at http://localhost:5200/api/productlist and https://localhost:7200/api/productlist.

## Build

```powershell
dotnet build FullStackSolution.slnx
dotnet build ClientApp/ClientApp.csproj
dotnet build ServerApp/ServerApp.csproj
```

To load the inventory dashboard in the browser, start both applications and open https://localhost:7201 or https://localhost:7201/fetchproducts. ClientApp reads the API base URL from `ClientApp/wwwroot/appsettings.json`.
