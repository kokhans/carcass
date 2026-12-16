# Getting Started

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- A code editor such as Visual Studio, JetBrains Rider, or Visual Studio Code

## Install packages

Add only the modules your application needs:

```bash
dotnet add package Carcass.Core
dotnet add package Carcass.Http
dotnet add package Carcass.Multitenancy.Core
dotnet add package Carcass.Metadata
dotnet add package Carcass.Data.EntityFrameworkCore
```

## Build and test the repository

```bash
dotnet restore Carcass.slnx --locked-mode
dotnet build Carcass.slnx -c Release --no-restore
dotnet test Carcass.slnx -c Release --no-build
```

## Local development

Start the local PostgreSQL infrastructure with Docker Compose v2:

```bash
pwsh ./scripts/UpInfrastructure.ps1
```

Pack and publish packages to a local feed:

```bash
pwsh ./scripts/NuGetPackAndPublish.ps1 -Version 1.0.0
```

Pass `-Source <path-or-url>` to target a different local feed or remote NuGet source, and `-ApiKey <key>` when pushing to a remote source.

## Next steps

- [Packages and dependency injection](packages.md) — package map, DI registrations, and per-module quickstarts.
- [Project README](../README.md) — feature overview and repository development commands.
