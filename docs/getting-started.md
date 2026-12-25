# Getting Started

## Prerequisites

- .NET 11 SDK
- A code editor such as Visual Studio, JetBrains Rider, or Visual Studio Code

## Install Packages

Add only the modules an application needs:

```bash
dotnet add package Carcass.Core
dotnet add package Carcass.Http
dotnet add package Carcass.OpenApi
dotnet add package Carcass.Multitenancy.Core
dotnet add package Carcass.Multitenancy.AspNetCore
dotnet add package Carcass.Data.Core
dotnet add package Carcass.Data.EntityFrameworkCore
dotnet add package Carcass.Data.MongoDb
dotnet add package Carcass.SignalR
dotnet add package Carcass.Metadata
dotnet add package Carcass.Logging
```

## Configure an ASP.NET Core Application

```csharp
using Carcass.Http.Results;
using Carcass.OpenApi.Options;
using Carcass.Multitenancy.AspNetCore.Extensions;
using Carcass.Multitenancy.AspNetCore.ResolutionStrategies;
using Carcass.Multitenancy.Core.Stores;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttp(configuration);
services.AddCarcassOpenApi(options =>
{
    options.Title = "Orders API";
    options.Version = "v1";
});
services
    .AddCarcassMultitenancyAspNetCore<MyTenant>()
    .WithTenantResolutionStrategy<HeaderTenantResolutionStrategy>()
    .WithTenantStore<InMemoryTenantStore<MyTenant>>();

WebApplication app = builder.Build();
app.UseCarcassHttp();
app.UseCarcassMultitenancy<MyTenant>();
app.MapCarcassHealthChecks();
app.UseCarcassOpenApi();
app.UseCarcassOpenApiUi();
app.Run();
```

## Build and Test the Repository

Run the full verification used by CI:

```bash
dotnet restore Carcass.slnx --locked-mode
dotnet format style Carcass.slnx --verify-no-changes --no-restore
dotnet build Carcass.slnx -c Release --no-restore
dotnet test Carcass.slnx -c Release --no-build
```

Run the benchmark console and Native AOT smoke sample from the repository root:

```bash
dotnet run --project benchmarks/Carcass.Benchmarks -c Release
dotnet publish samples/Carcass.AotSmoke/Carcass.AotSmoke.csproj -c Release -r osx-arm64 --self-contained true
```

The runnable Orders sample and its SQLite tests are in `samples/Carcass.Sample.Orders` and `tests/Carcass.Sample.Orders.UnitTests`.

## Local NuGet Packaging

Pack and publish packages to a local feed:

```bash
pwsh ./scripts/NuGetPackAndPublish.ps1 -Version 3.0.0
```

Pass `-Source <path-or-url>` to target a different local feed or remote NuGet source, and `-ApiKey <key>` when pushing to a remote source.
