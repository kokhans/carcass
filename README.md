<p align="center">
  <img src="icon.svg" alt="Carcass logo" width="160" height="160">
</p>

# Carcass [![GitHub](https://img.shields.io/github/license/kokhans/carcass?style=flat-square)](LICENSE)

**Carcass** is a **free, open-source, community-driven infrastructure framework** built on **.NET 11** for creating **modern, scalable applications**.

## ✨ Features

Carcass offers a wide range of features designed to **accelerate application development** and **ensure maintainability**.

### 🧩 Modular Architecture

Carcass follows a **modular design**, allowing applications to be composed **flexibly** with **independent, reusable components**.

### ☁️ Cloud-Native Support

Built for **modern cloud environments**, Carcass enables **efficient serverless execution**, **distributed computing**, and **seamless scalability**.

### 📐 Domain-Driven Design (DDD)

Carcass is designed around **DDD principles**, providing a **structured** approach to software design, focusing on **business logic** and **clear domain boundaries**.

### 🔀 Command Query Responsibility Segregation (CQRS)

Separates **command and query responsibilities**, improving **scalability**, **maintainability**, and **performance** in **data-driven applications**.

### 🔁 Event Sourcing

Stores all **state changes** as a **sequence of events**, ensuring **immutability, auditability**, and support for **event-driven architectures**.

### 🏨 Multitenancy

Comprehensive **multitenancy support** allows seamless development of **SaaS applications**, enabling **tenant isolation** and **shared resources**.

### 📝 Audit Logging

Every **system change** is logged to provide **traceability**, **accountability**, and **insights** into **application behavior** over time.

### ⚡ Real-Time Communication

Carcass includes **real-time capabilities** built with **SignalR**, enabling **instant updates** and **interactive experiences**.

### 🔒️ Security

Carcass includes built-in **authentication**, **authorization**, and **data protection** primitives, along with claim, permission, and identity accessors, ensuring **robust security measures**.

## 🚀 Getting Started

### ✅ Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- [Visual Studio](https://visualstudio.microsoft.com/vs/), [Rider](https://www.jetbrains.com/rider/), or [Visual Studio Code](https://code.visualstudio.com/)

### 📥 Installation

To install `Carcass.Core` via the .NET CLI, execute the following command:

```bash
dotnet add package Carcass.Core
```

Install only the modules an application needs:

```bash
dotnet add package Carcass.Http
dotnet add package Carcass.OpenApi
dotnet add package Carcass.Multitenancy.Core
dotnet add package Carcass.Multitenancy.AspNetCore
dotnet add package Carcass.Data.EntityFrameworkCore
```

### 🗃️ Local NuGet

To pack and publish NuGet packages locally, use the provided `NuGetPackAndPublish.ps1` script. This script automates the process of **building, packing**, and **adding NuGet packages** to your local NuGet repository.

1. Open a **PowerShell terminal** at the root of the project.
2. Run the following command:

   ```powershell
   pwsh ./scripts/NuGetPackAndPublish.ps1 -Version '<version>'
   ```

   Replace `<version>` with the **package version** (e.g., `'3.0.0'`, `'3.0.0-beta1'`). Note the single quotes around the version.

3. The packaged files are saved in the `nupkgs` directory and published to the local `local-feed` directory by default. Use `-Source`, `-ApiKey`, or `-SkipRestore` to customize publishing.

## 📦 Packages

- [Carcass.Core](https://www.nuget.org/packages/Carcass.Core) – Core **abstractions, accessors, result types, JSON serialization, helpers, and extensions**.

### Data

- [Carcass.Data.Core](https://www.nuget.org/packages/Carcass.Data.Core) – **Domain-Driven Design, sessions, CQRS, and Event Sourcing** core **abstractions, interfaces, and types** used by **Carcass.Data.\*** libraries.
- [Carcass.Data.EntityFrameworkCore](https://www.nuget.org/packages/Carcass.Data.EntityFrameworkCore) – **Domain-Driven Design, sessions, CQRS, and Event Sourcing** built with **Entity Framework Core**.
- [Carcass.Data.MongoDb](https://www.nuget.org/packages/Carcass.Data.MongoDb) – **Domain-Driven Design, sessions, CQRS, and Event Sourcing** built with **MongoDB**.

### HTTP

- [Carcass.Http](https://www.nuget.org/packages/Carcass.Http) – **HTTP abstractions and pipeline helpers** for **ASP.NET Core** applications.

### Logging

- [Carcass.Logging](https://www.nuget.org/packages/Carcass.Logging) – **High-performance logging adapter** built for **.NET logging infrastructure**, with structured redaction and scope enrichment.

### Metadata

- [Carcass.Metadata](https://www.nuget.org/packages/Carcass.Metadata) – **Metadata management** for structuring and isolating tenant-aware data.

### Multitenancy

- [Carcass.Multitenancy.Core](https://www.nuget.org/packages/Carcass.Multitenancy.Core) – **Tenant isolation, lifecycle management, and resource sharing** core **abstractions, interfaces, and types** used by **Carcass.Multitenancy.\*** libraries.
- [Carcass.Multitenancy.AspNetCore](https://www.nuget.org/packages/Carcass.Multitenancy.AspNetCore) – **Tenant resolution, middleware, and request integration** built with **ASP.NET Core**.

### OpenAPI

- [Carcass.OpenApi](https://www.nuget.org/packages/Carcass.OpenApi) – **OpenAPI documentation, schema conventions, transformers, and UI index** built with **ASP.NET Core OpenAPI**.

### Real-Time Communication

- [Carcass.SignalR](https://www.nuget.org/packages/Carcass.SignalR) – **Real-time communication** built with **SignalR**.

## 📚 Documentation

- [Getting Started](docs/getting-started.md)
- [Packages and Dependency Injection](docs/packages.md)
- [Releasing](docs/releasing.md)
- [Security Policy](SECURITY.md)
- [Contributing](CONTRIBUTING.md)

## 📜 License

This project is licensed under the [MIT license](LICENSE).
