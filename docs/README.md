# Carcass Documentation

Carcass is a modular infrastructure framework for .NET applications. The guides explain the design rules, application flows, and composition patterns. The project documents describe each package, its registration APIs, its contracts, and its failure behavior.

## Start Here

- [Getting Started](getting-started.md): prerequisites, package installation, minimal application setup, and repository commands.
- [Packages and Dependency Injection](packages.md): complete package map and registration quickstarts.
- [Architecture](architecture.md): design rules, package boundaries, dependency direction, and request-to-storage flows.
- [Package Selection](guides/package-selection.md): choose the smallest set of packages for each application shape.

## Architecture and Domain Guides

- [Domain-Driven Design](guides/domain-driven-design.md): entities, aggregate roots, value objects, domain events, invariants, and aggregate boundaries.
- [Behavior-Driven Development](guides/bdd.md): Given/When/Then naming, domain and event-sourcing examples, and optional Cucumber-compatible tooling.
- [CQRS and Explicit Handlers](guides/cqrs.md): write and read responsibilities, direct handler calls, transaction boundaries, and projection ownership.
- [Event Sourcing](guides/event-sourcing.md): aggregate replay, explicit event registration, upcasters, snapshots, metadata, concurrency, and provider storage.
- [Sessions, Transactions, Outbox, and Inbox](guides/sessions-outbox-inbox.md): explicit transactions, atomic event and outbox writes, retries, idempotency, and hosting.
- [Data Providers](guides/data-providers.md): Entity Framework Core and MongoDB isolation modes, schema behavior, indexes, transactions, and query patterns.
- [Multitenancy](guides/multitenancy.md): tenant models, ambient context, scopes, resolution strategies, options, and cross-flow metadata.
- [Result Usage](guides/result-usage.md): when to return `Result<T>`, when to return values, and when to throw or map failures.
- [No-Framework Boundaries](guides/no-framework-boundaries.md): why Carcass does not provide a BDD runner, dispatcher, projection daemon, or stream engine.

## API and Integration Guides

- [HTTP API Contracts](guides/http-api-contracts.md): middleware order, validation, ProblemDetails mapping, Result responses, CORS, rate limiting, health endpoints, and identity helpers.
- [OpenAPI](guides/openapi.md): native OpenAPI 3.2 documents, XML documentation, schema conventions, transformers, failure responses, and the UI index.
- [SignalR](guides/signalr.md): typed hubs, publishers, envelopes, tenant targeting, validation, outbox dispatch, metrics, and authentication refresh.
- [Logging](guides/logging.md): logger adapters, structured redaction, safe scope enrichment, and trace correlation.
- [Metadata](guides/metadata.md): validated in-memory metadata, tenant isolation, ad-hoc overrides, and conflict strategies.
- [Observability](guides/observability.md): activity sources, meters, metrics, tags, health checks, and end-to-end trace flows.

## Engineering Guides

- [Testing](guides/testing.md): testing layers, Given/When/Then, fakes, SQLite in-memory tests, and provider integration tests.
- [AOT and Trimming](guides/aot-trimming.md): source-generated event serialization, Native AOT publishing, reflection boundaries, and smoke verification.
- [Performance](guides/performance.md): benchmark workloads, methodology, recorded results, and the ten percent regression rule.
- [Security](guides/security.md): authentication integration, tenant isolation, validation, redaction, headers, dependency auditing, and operational hygiene.

## Project Documents

- [Carcass.Core](projects/carcass-core.md)
- [Carcass.Http](projects/carcass-http.md)
- [Carcass.Logging](projects/carcass-logging.md)
- [Carcass.Metadata](projects/carcass-metadata.md)
- [Carcass.OpenApi](projects/carcass-openapi.md)
- [Carcass.SignalR](projects/carcass-signalr.md)
- [Carcass.Multitenancy.Core](projects/carcass-multitenancy-core.md)
- [Carcass.Multitenancy.AspNetCore](projects/carcass-multitenancy-aspnetcore.md)
- [Carcass.Data.Core](projects/carcass-data-core.md)
- [Carcass.Data.EntityFrameworkCore](projects/carcass-data-entityframeworkcore.md)
- [Carcass.Data.MongoDb](projects/carcass-data-mongodb.md)
- [Samples](projects/samples.md)
- [Benchmarks](projects/benchmarks.md)
- [Tests](projects/tests.md)

## Operations and Reference

- [Releasing](releasing.md): versioning, verification, packing, and publication workflow.
- [Extension Audit](reference/extensions-audit.md): complete classification of removed and retained extension methods.

