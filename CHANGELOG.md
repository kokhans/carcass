# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [3.0.0] - 2026-12-25

### Added

- `Carcass.OpenApi` native .NET 11 OpenAPI 3.2 document generation with XML documentation, deprecation mapping, security schemes, tenant and correlation headers, schema conventions, multi-document support, transformer hooks, and a lightweight UI index.
- Tenant-aware data contracts in `Carcass.Data.Core` for transactional sessions, tenant data options, specifications, audit redaction, event sourcing, snapshots, checkpoints, outbox, and inbox.
- Entity Framework Core shared database, database-per-tenant, and schema-per-tenant isolation with tenant filters, assignment, protected updates, soft delete, audit v2 metadata, event sourcing, snapshots, checkpoints, transactional outbox, and inbox support.
- MongoDB database-per-tenant and collection prefix isolation with tenant filters, assignment, soft delete, audit parity, event sourcing, snapshots, checkpoints, outbox, and inbox support.
- Native HTTP pipeline registration with correlation handling, security headers, ProblemDetails mapping, `Result` HTTP mapping, scoped identity accessors, claim and permission helpers, expanded CORS options, rate limiting, health checks, output cache, response compression, and OpenTelemetry semantic attributes.
- Logging redaction and safe correlation, tenant, and user scope enrichment in `Carcass.Logging`.
- Typed SignalR hubs, publishers, envelopes, tenant-scoped targeting, connection tracking, validation, safe error mapping, authentication refresh support, outbox dispatch, metrics, and recording test publisher.
- Full package documentation in sibling `README.md` files and per-package README packing with coverage verification.
- Result helpers and non-generic `Result` support in `Carcass.Core`.
- Header, path, claim, composite, and host-based multitenancy resolution strategies.
- Validated, tenant-aware metadata storage and accessors in `Carcass.Metadata`.
- JSON provider async stream overloads, `TryDeserialize` semantics, value-type support, and invariant-culture `DateOnly`/`TimeOnly` converters.
- Regression and integration tests, plus coverage collection in CI.
- Repository agent guidance in `AGENTS.md`.

### Changed

- Migrated to .NET 11 and the `Carcass.slnx` solution format.
- Replaced `MediatR` with `MediatR.Contracts` `2.0.1` (Apache-2.0) to keep the `INotification` contract without the `RPL-1.5` implementation package.
- Centralized package versions in `Directory.Packages.props`, enabled lock files, and enabled `NuGetAudit`.
- Modernized CI workflows, PowerShell scripts, README, package documentation, and NuGet package metadata.
- Completed a refactoring and correctness pass across core, data, multitenancy, HTTP, SignalR, and logging modules.
- Removed internal `ServiceProviderLocator` usage from production modules while retaining `ServiceProviderLocator` and `AddCarcassServiceProviderLocator` as an optional fallback for non-injectable framework scenarios.
- Consolidated JSON serialization into `Carcass.Core`, with the `ISerializationProvider` abstraction in `Carcass.Core.Abstracts` and the System.Text.Json implementation and converters in `Carcass.Core.Json`.
- Replaced `IJsonProvider` with `ISerializationProvider`; `AddCarcassSystemTextJsonProvider` registers both `ISerializationProvider` and `ISystemTextJsonProvider`.
- Automated `CHANGELOG.md` updates with `git-cliff` and GitHub Actions, and automated GitHub Release notes in `release.yml`.

### Removed

- `Carcass.Swashbuckle`, replaced by `Carcass.OpenApi` and native `Microsoft.AspNetCore.OpenApi` document generation.
- Deprecated modules and samples: Azure Functions, Elasticsearch, EventStoreDB, Firebase, Firestore, Media, and NewtonsoftJson.
- YAML provider packages `Carcass.Yaml.Core` and `Carcass.Yaml.YamlDotNet`, and the `YamlDotNet` dependency.
- Separate JSON packages `Carcass.Json.Core` and `Carcass.Json.SystemTextJson`.

### Security

- Removed the vulnerable `YamlDotNet` `18.1.1` dependency3.0.0...HEAD
  [3.0.0]: https://github.com/kokhans/carcass/compare/2.0.0...3.0.0 YAML support (GHSA-r5w3-c3gf-w53h).

[Unreleased]: https://github.com/kokhans/carcass/compare/2.0.0...HEAD
