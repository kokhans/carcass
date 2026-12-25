# Carcass Framework Roadmap and Deep Analysis



## Purpose and Baseline



- Carcass targets `net11.0` and provides reusable infrastructure building blocks rather than a full application platform.

- The current source tree contains 11 packages: `Carcass.Core`, `Carcass.Http`, `Carcass.Logging`, `Carcass.Metadata`, `Carcass.OpenApi`, `Carcass.SignalR`, `Carcass.Data.Core`, `Carcass.Data.EntityFrameworkCore`, `Carcass.Data.MongoDb`, `Carcass.Multitenancy.Core`, and `Carcass.Multitenancy.AspNetCore`.

- Every source project now has a matching unit test project, with shared test helpers in `tests/Carcass.Testing`; the solution passes 414 tests.

- The framework keeps `Carcass.Core` free of ASP.NET Core, Entity Framework Core, MongoDB, and third-party container dependencies.

- Dependency injection uses `Microsoft.Extensions.DependencyInjection`; new functionality must fit that model without container replacement or per-tenant child-container emulation.

- This plan orders work by user value, architectural cohesion, tenant safety, and maintenance cost.

- New packages and third-party dependencies require explicit approval because they expand the public support surface and lock files.



## Current Package Assessment



| Package | Current Strengths | Main Gaps |

| --- | --- | --- |

| `Carcass.Core` | `Result<T>`, `ResultExecutor`, System.Text.Json providers and converters, accessors, `ArgumentVerifier`, helpers, and 464 extension methods in 35 non-partial classes. | No module composition, caching, event, current-user, validation, or feature abstractions. `ServiceProviderLocator` and dependency store APIs need a deprecation review. Extension growth needs governance. |

| `Carcass.Multitenancy.Core` | Ambient tenant context, nested scopes, tenant builder, options, configuration-bound tenant options, in-memory store, resolution contracts, and strict resolution options. | Tenant stores are in-memory only. There is no tenant store caching, tenant lifecycle contract, explicit cross-tenant administrative scope, or durable tenant metadata model. |

| `Carcass.Multitenancy.AspNetCore` | Header, path, claim, host, and composite strategies, middleware, request feature, and HTTP extensions. | Resolution is request-bound and has no caching decorator or endpoint metadata integration. Background consumers rely on manual scope restoration. |

| `Carcass.Data.Core` | Provider-neutral sessions, transactional session contracts, tenant data options, audit contracts and redaction, event sourcing, outbox and inbox contracts, and specifications. | Sessions have no ambient scope or completion callbacks. Outbox processing has no hosted worker or generic dispatcher. Audit has no request or service-level store. `MediatR.Contracts` is used only for `IAuditEntryNotification`. Data filters cannot be temporarily disabled with an explicit administrative scope. |

| `Carcass.Data.EntityFrameworkCore` | Shared database, database-per-tenant, and schema-per-tenant isolation, query filters, audit interceptor, soft delete, event store, snapshots, checkpoints, outbox, and inbox. | No concurrency stamp contract, migration helper contract, index or model validation report, or audited query-filter bypass. Provider-specific read models and bulk operations remain application responsibilities. |

| `Carcass.Data.MongoDb` | Sessions, tenant filters, soft delete, audit parity, event store, snapshots, checkpoints, outbox, and inbox. | Schema-per-tenant isolation is intentionally unsupported. There is no index or initialization hook. `MongoDbSession` uses partial files that conflict with the no-partial-class direction. |

| `Carcass.Http` | HTTP pipeline bootstrap, correlation, ProblemDetails, Result mapping, security headers, identity accessors, claim and permission helpers, CORS, rate limiting, health checks, output cache, compression, and telemetry helpers. | Claim helpers are not a permission system. No current-user abstraction, validation ProblemDetails pipeline, tenant-aware rate-limit partitioning, readiness checks, or standardized ActivitySource and Meter contract. |

| `Carcass.Logging` | Typed and non-generic logger adapters, redaction, and safe contextual scopes. | Logging is intentionally sink-agnostic. There is no audit bridge, trace and span scope enrichment, or structured redaction coverage report. |

| `Carcass.Metadata` | Tenant-aware in-memory metadata, validation, and conflict-aware ad-hoc metadata. | No durable provider, serialization contract, TTL, versioning, typed accessors, or metadata change notifications. |

| `Carcass.OpenApi` | OpenAPI 3.2 documents, XML documentation, schema conventions, transformer hooks, multi-document support, security metadata, and a document index UI. | The UI is not interactive. Security definitions and versioning options need broader scenarios. No example generation contract. |

| `Carcass.SignalR` | Typed hubs, publishers, envelopes, tenant targeting, connection tracking, validation, error filtering, outbox dispatch, metrics, and a recording test publisher. | Connection tracking and metrics are process-local. Outbox dispatch needs a hosted bridge. Backplane and authentication configuration remain application concerns. |



## Refactoring and Cleanup Plan



### Core Contracts and API Surface



- **`ArgumentVerifier`:** Align XML documentation with `CallerArgumentExpression` behavior, add tests for implicit argument names, and keep a separate whitespace validator if string rules need clearer semantics.

- **`ServiceProviderLocator`:** Keep it for v3 compatibility, mark it obsolete in the next major version, and prefer constructor injection or `IServiceProvider` in all new code.

- **`DependencyStore`, `DependencyResolver`, and `DependencyDescriptorAttribute`:** Treat these as legacy unless the module system adopts them directly; deprecate or remove them in v4.

- **Extensions:** Freeze growth without an API review, remove ambiguous overloads, benchmark hot paths, and keep one class per file with no partial extension files.

- **`Result<T>` and `ResultExecutor`:** Add consistent generic and non-generic use cases only where call sites exist; avoid duplicating exception-to-Result logic across modules.

- **JSON providers:** Add source-generation and trimming guidance, validate `SystemTextJsonSettings` defaults, and keep serialization contracts independent from provider packages.

- **Accessors:** Keep correlation, tenant, and user accessors small; introduce a broader current-user contract in the authorization package instead of expanding `Carcass.Core`.



### Sessions and Data



- **Sessions remain the unit-of-work abstraction:** Do not reintroduce `IUnitOfWork`; extend sessions with ambient scope support and transaction completion callbacks.

- **Ambient session scope:** Add a provider-neutral scope factory that reuses an active session, begins or joins transactions explicitly, and restores state for background work.

- **Completion callbacks:** Add commit and rollback callbacks so outbox messages, integration events, and audit records dispatch only after a successful commit.

- **Outbox processing:** Add a generic dispatcher abstraction, retry and dead-letter options, and a hosted worker once background jobs exist.

- **Inbox handling:** Add an idempotent handler wrapper that records message identifiers through `IInboxStore` before application work runs.

- **Event sourcing:** Add default stream naming and snapshot resolution conventions, registration helpers for upgraders, and clearer concurrency failure metadata.

- **Provider parity:** Add concurrency stamp contracts, index and migration hook contracts, and audited query-filter bypass to both relational and MongoDB providers where the provider supports it.

- **Data filtering:** Add an explicit `IDataFilter` scope for disabling soft-delete and tenant filters in audited administrative flows; never disable filters implicitly.

- **Audit expansion:** Add request and service audit scopes, an audit store and query contract, and entity history reads while reusing existing redaction options.

- **Dependency removal:** Replace `IAuditEntryNotification : INotification` with a Carcass notification contract in v4 and remove `MediatR.Contracts` from `Carcass.Data.Core`.

- **MongoDb session layout:** Replace the `MongoDbSession` partial files with one cohesive class or extracted collaborators that do not require partial declarations.



### Multitenancy



- **Tenant stores:** Add durable `ITenantStore<TTenant>` providers and a tenant store caching decorator with invalidation.

- **Tenant resolution cache:** Cache resolved tenant identifiers per request or explicit scope with strict invalidation and no cross-tenant leakage.

- **Cross-tenant administration:** Add an explicit administrative scope that runs without an ambient tenant, disables tenant filters only with audit logging, and restores the previous scope.

- **Background propagation:** Capture the current tenant when queuing jobs and integration events, then restore it through `ITenantScopeFactory` before execution.

- **Tenant lifecycle:** Define contracts for tenant creation, activation, suspension, and deletion events without coupling to a specific persistence provider.

- **Tenant options:** Keep tenant options and tenant-aware factories as the supported extension mechanism; do not emulate per-tenant service registration overrides.



### HTTP, Logging, Metadata, OpenAPI, and SignalR



- **HTTP identity:** Introduce a current-user abstraction and permission checker; keep claim helpers as low-level extensions.

- **HTTP validation:** Map validation failures to ProblemDetails consistently and expose an endpoint filter for request validation.

- **HTTP resilience:** Add tenant-aware rate-limit partitioning, readiness and liveness health checks, and distributed limiter guidance.

- **HTTP observability:** Standardize `ActivitySource` and `Meter` names and tags across HTTP, data, outbox, and SignalR.

- **Logging:** Add optional trace, span, user, and tenant scope enrichment; keep the package free of log sinks.

- **Metadata:** Add a serializable value contract, durable provider abstractions, TTL and versioning options, typed accessors, and change notifications.

- **OpenAPI:** Add optional interactive UI integration through a separate package, broader security scheme support, examples, and document versioning metadata.

- **SignalR:** Add a hosted outbox dispatch bridge, optional distributed connection tracking contract, OpenTelemetry metrics, and clearer authentication guidance.



### Tests and Documentation



- **Per-source test projects:** Keep one unit test project for every `src` project and add a matching project when a source project is added.

- **Shared test support:** Keep `tests/Carcass.Testing` internal to the repository until its API stabilizes; decide later whether to publish it as `Carcass.Testing`.

- **Test coverage rules:** Cover happy paths, failure paths, tenant isolation, cancellation, disposal, retries, and concurrency for every new module.

- **Documentation rules:** Every new package needs a sibling `README.md`, a solution entry, lock files, and updates to `docs/getting-started.md` and `docs/packages.md`.

- **Architecture checks:** Add tests that verify `Carcass.Core` has no forbidden dependencies and that provider packages do not reference each other.



## Removal and Consolidation Candidates

| Candidate | Current Use | Recommendation |
| --- | --- | --- |
| `DependencyStore`, `DependencyResolver`, and `DependencyDescriptorAttribute` | Small legacy API surface in `Carcass.Core` with limited test and package use. | Deprecate in v3, remove in v4 unless `Carcass.Modularity` adopts the attribute as module metadata. |
| `ServiceProviderLocator` | Compatibility fallback for APIs that cannot use constructor injection. | Keep for v3, mark obsolete, and remove from recommended patterns in v4. |
| `MediatR.Contracts` reference | Used only by `IAuditEntryNotification : INotification` in `Carcass.Data.Core`. | Replace with a Carcass notification contract in v4 and remove the dependency. |
| `MongoDbSession` partial files | `MongoDbSession.cs`, `MongoDbSession.Read.cs`, and `MongoDbSession.Write.cs` split one type. | Consolidate into one file or extract explicit collaborators without partial declarations. |
| Duplicate identity accessors | `Carcass.Core` user accessors and `Carcass.Http` HTTP user accessors overlap with a future current-user contract. | Keep v3 compatibility, then evaluate a single current-user abstraction in v4. |
| Extension overloads | A few helpers have multiple near-identical overloads. | Audit ambiguity and remove overloads that add no distinct behavior. |
| Retired v2 packages | Former package families such as `Carcass.Swashbuckle`, `Carcass.Json.*`, and `Carcass.Yaml.*` are no longer in the solution. | Keep them retired; require a separate proposal and dependency review before restoring any of them. |

## Missing Capabilities and Proposed Packages



### Package Proposal Summary



| Priority | Proposed Package | Purpose | Initial Dependencies | Decision Gate |

| --- | --- | --- | --- | --- |

| P0 | `Carcass.Modularity` | Module graph, lifecycle hooks, and assembly registration conventions. | `Carcass.Core`, dependency injection abstractions. | Approve project addition and public API. |

| P1 | `Carcass.Caching` | Tenant-aware cache abstraction with an in-memory provider and distributed provider contract. | `Carcass.Core`, dependency injection abstractions. | Approve whether to reuse `Microsoft.Extensions.Caching.Abstractions`. |

| P1 | `Carcass.Events` | Local event bus, integration event contracts, handler discovery, and outbox bridge. | `Carcass.Core`; optional bridge package or `Carcass.Data.Core` integration. | Approve package boundary with data outbox. |

| P1 | `Carcass.BackgroundJobs` | Queued jobs, periodic workers, retries, and hosted execution. | `Carcass.Core`, hosting abstractions. | Approve hosting dependency. |

| P1 | `Carcass.Authorization` | Current-user contract, permission definitions, permission checker, and resource checks. | `Carcass.Core`; HTTP policy integration in `Carcass.Http`. | Approve whether current user belongs here or in `Carcass.Core`. |

| P2 | `Carcass.Settings` | Global, tenant, and user settings with validation and caching. | `Carcass.Core`, `Carcass.Multitenancy.Core`, `Carcass.Caching`. | Approve package count and provider model. |

| P2 | `Carcass.Features` | Named feature flags with tenant and user evaluation. | `Carcass.Core`, `Carcass.Multitenancy.Core`, `Carcass.Settings`, `Carcass.Caching`. | Decide whether to merge into `Carcass.Settings`. |

| P2 | `Carcass.Validation` | Validation contracts, DataAnnotations adapter, and validation pipeline hooks. | `Carcass.Core`; ProblemDetails integration in `Carcass.Http`. | Approve optional FluentValidation integration separately. |

| P2 | `Carcass.DistributedLocking` | Distributed lock abstraction with in-memory and provider-backed implementations. | `Carcass.Core`; provider packages later. | Approve provider strategy. |

| P3 | `Carcass.Storage` | BLOB storage abstraction with memory and local providers. | `Carcass.Core`; cloud providers as separate packages. | Defer until a consumer needs it. |

| P3 | `Carcass.Templating` | Text template abstractions and a simple token renderer. | `Carcass.Core`; optional engine integration later. | Defer until email or notification work needs it. |

| P3 | `Carcass.Emailing` | Email sender abstraction and provider contracts. | `Carcass.Core`; SMTP provider as a separate package. | Defer until a consumer needs it. |

| P3 | `Carcass.Data.Seeding` | Seeding contracts and ordered seed runner for providers. | `Carcass.Data.Core` and selected provider. | Defer until tenant provisioning is planned. |



### P0: Carcass.Modularity



- **Problem:** Consumers compose packages manually through many `AddCarcass...` calls, and there is no dependency graph or startup lifecycle for multi-package applications.

- **Scope:** Module marker interface, dependency attributes, topological ordering, `ConfigureServices` hooks, initialization and shutdown hooks, assembly scanning, and duplicate registration diagnostics.

- **Public API sketch:**



```csharp

public interface ICarcassModule

{

    void ConfigureServices(IServiceCollection services, IConfiguration configuration);



    Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default);

}



[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]

public sealed class DependsOnAttribute(Type moduleType) : Attribute;



services.AddCarcassModules<MyApplicationModule>();

```



- **Design rules:** Modules must be deterministic, idempotent, and safe for repeated registration; module discovery must not require reflection at request time.

- **Integration:** Existing packages expose optional module classes while keeping their current `AddCarcass...` extension methods as the stable low-level API.

- **Non-goals:** No Autofac integration, no per-tenant module graphs, and no runtime plugin loading in the first release.

- **Tests:** Cover circular dependencies, duplicate modules, dependency ordering, repeated registration, and initialization failure rollback.

- **Exit criteria:** A sample solution composes at least three Carcass packages through modules, and existing direct registration tests remain unchanged.



### P1: Carcass.Caching



- **Problem:** Tenant-aware caching is required by settings, features, metadata, permission checks, tenant resolution, and application services, but the framework currently has no cache abstraction.

- **Scope:** Cache item options, absolute and sliding expiration, tenant-aware key prefixing, tag-based invalidation, stampede protection, and an in-memory provider.

- **Public API sketch:**



```csharp

public interface ICarcassCache

{

    Task<T?> GetOrSetAsync<T>(

        string key,

        Func<CancellationToken, Task<T>> factory,

        CacheEntryOptions? options = null,

        CancellationToken cancellationToken = default

    );



    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    Task RemoveByTagAsync(string tag, CancellationToken cancellationToken = default);

}

```



- **Design rules:** Cache keys include tenant scope by default; administrative global keys must be explicit; serialization must remain provider-specific.

- **Provider strategy:** Reuse `Microsoft.Extensions.Caching.Abstractions` if it covers the contract; otherwise add a minimal abstraction and keep Redis and database providers optional.

- **Tests:** Cover expiration, tag invalidation, tenant isolation, concurrent factory invocation, cancellation, and value-type handling.

- **Exit criteria:** Settings, features, and tenant resolution can consume the cache without depending on a distributed provider.



### P1: Carcass.Events



- **Problem:** Event sourcing events are domain events, SignalR has its own outbox dispatcher, and the framework has no general event bus for application integration events.

- **Scope:** Handler contracts, local in-process publishing, handler registration, tenant-aware publishing, transactional outbox enqueueing, and idempotent consumption through the existing inbox contract.

- **Public API sketch:**



```csharp

public interface IIntegrationEvent;



public interface IEventHandler<in TEvent> where TEvent : IIntegrationEvent

{

    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken = default);

}



public interface ILocalEventBus

{

    Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)

        where TEvent : IIntegrationEvent;

}

```



- **Design rules:** In-process publishing is synchronous with respect to handler failures unless configured otherwise; outbox publishing decouples durability from delivery.

- **Design rules:** Event payloads are immutable records or JSON-serializable contracts; handlers declare idempotency through inbox-aware wrappers.

- **Integration:** Existing `OutboxMessage`, `IOutboxStore`, and `OutboxProcessor` remain provider-neutral building blocks; the event bridge uses transaction completion callbacks from sessions.

- **Tests:** Cover handler ordering, missing handlers, handler failure, retry, duplicate delivery, tenant propagation, and transaction rollback.

- **Exit criteria:** A consumer can publish an integration event inside a session, persist the outbox entry atomically, and dispatch it after commit without SignalR-specific code.



### P1: Carcass.BackgroundJobs



- **Problem:** Outbox processing, tenant provisioning, periodic cleanup, and integration event retries need a shared hosted execution model.

- **Scope:** Queued job contracts, job arguments, retry and backoff policy, periodic worker abstraction, tenant context capture, and an in-memory hosting implementation.

- **Public API sketch:**



```csharp

public interface IBackgroundJobManager

{

    Task<string> EnqueueAsync<TJob, TArgs>(

        TArgs args,

        CancellationToken cancellationToken = default

    ) where TJob : IBackgroundJob<TArgs>;

}



public interface IBackgroundJob<in TArgs>

{

    Task ExecuteAsync(TArgs args, CancellationToken cancellationToken = default);

}

```



- **Design rules:** Jobs resolve a new service scope, restore the captured tenant, and never reuse request-scoped services across jobs.

- **Provider strategy:** Provide an in-memory implementation first; add Hangfire, Quartz, or RabbitMQ integrations only as separate approved packages.

- **Tests:** Cover retry backoff, cancellation, tenant restoration, handler exceptions, shutdown behavior, and duplicate execution protection.

- **Exit criteria:** The outbox processor runs through the hosted worker, and application code can enqueue a job without referencing a third-party scheduler.



### P1: Carcass.Authorization



- **Problem:** `Carcass.Http` exposes claim and permission string helpers, but there is no permission definition system, policy integration, current-user abstraction, or resource-based authorization contract.

- **Scope:** Current-user contract, permission definitions and providers, permission checker, permission grant store contract, ASP.NET Core policy integration, and resource authorization hooks.

- **Public API sketch:**



```csharp

public interface IPermissionChecker

{

    Task<bool> IsGrantedAsync(

        string permissionName,

        string? resourceKey = null,

        CancellationToken cancellationToken = default

    );

}



public sealed record PermissionDefinition(string Name, string? ParentName = null, bool IsEnabledByDefault = false);

```



- **Design rules:** Permission names are constants or definitions, not ad hoc strings in endpoint attributes; tenant scope is part of grant evaluation.

- **Integration:** `Carcass.Http` adds policy provider registration and endpoint conventions; `Carcass.Logging` enriches scopes with user and tenant identifiers.

- **Tests:** Cover parent permission inheritance, disabled permissions, tenant-scoped grants, resource checks, anonymous callers, and authorization failure ProblemDetails.

- **Exit criteria:** An endpoint can require a permission definition, a test checker can grant or deny it, and the response uses a stable ProblemDetails contract.



### P2 and P3 Modules



- **Settings and features:** Resolve values in order from user, tenant, global default, and configuration; cache resolved values; invalidate on tenant change; keep provider stores replaceable.

- **Validation:** Define a small `IValidator<T>` pipeline, adapt DataAnnotations, and expose ProblemDetails integration without forcing FluentValidation on consumers.

- **Distributed locking:** Start with an in-memory implementation and add provider packages after jobs and outbox require multi-instance coordination.

- **Storage, templating, and emailing:** Defer until a concrete consumer exists; keep the old `Carcass.Media.*` packages retired until a replacement design is approved.

- **Data seeding:** Add ordered seed contracts and provider hooks when tenant provisioning is implemented.



## ABP-Inspired Feature Evaluation



| ABP Capability | ABP Pattern | Carcass Decision | Rationale and Plan |

| --- | --- | --- | --- |

| Modularity | `AbpModule`, `[DependsOn]`, `ConfigureServices`, and application initialization hooks. | Adopt selectively. | Add `Carcass.Modularity` with deterministic graph ordering and hooks while preserving direct `AddCarcass...` registration methods. |

| Dependency injection conventions | Marker interfaces and attributes for automatic registration. | Adopt in a limited form. | Assembly scanning belongs in `Carcass.Modularity`; avoid hidden registration magic in `Carcass.Core`. |

| Unit of Work | Ambient unit-of-work scope with transactions and completion callbacks. | Adapt to sessions. | Sessions already represent the unit of work; add ambient session scope and completion callbacks instead of a second `IUnitOfWork` abstraction. |

| Local and distributed event bus | Local event bus plus distributed event bus integrations. | Adopt core, defer transports. | Add `Carcass.Events` and bridge it to the existing outbox; add provider integrations only after transport requirements are known. |

| Background jobs and workers | Queued jobs, periodic workers, and provider integrations. | Adopt core, defer providers. | Add an in-memory hosted implementation in `Carcass.BackgroundJobs` and use it for outbox processing. |

| Distributed caching | Cache abstraction with memory and Redis providers. | Adopt core, defer distributed provider. | Add tenant-aware `Carcass.Caching`; approve Redis only when a multi-instance requirement exists. |

| Authorization and permissions | Permission definitions, checkers, policies, and resource authorization. | Adopt. | Add `Carcass.Authorization` and integrate policy support in `Carcass.Http`; existing claim helpers remain as low-level building blocks. |

| Feature management and settings | Feature flags and settings scoped by tenant and user. | Adopt after caching and multitenancy. | Add `Carcass.Settings` and `Carcass.Features` with layered resolution and cache invalidation. |

| Validation | Validation abstractions and FluentValidation integration. | Adopt core, defer FluentValidation. | Add `Carcass.Validation` with DataAnnotations support; approve FluentValidation only if consumers request it. |

| Audit logging and entity histories | Request, service, and method auditing with entity property histories. | Extend existing audit. | Keep provider audit entries and redaction; add request and service audit scopes and a queryable audit store contract. |

| Data filtering | Enable and disable filters such as soft delete and multi-tenancy. | Adopt with safeguards. | Add explicit, audited `IDataFilter` scopes to data providers; prohibit implicit bypass. |

| Distributed locking | Named locks across nodes with provider integrations. | Defer until jobs and outbox need multi-instance coordination. | Add `Carcass.DistributedLocking` when the provider strategy is approved. |

| Concurrency check | Optimistic concurrency stamp on entities. | Adopt optional contracts. | Add concurrency stamp contracts and provider handling without forcing every entity to use one. |

| Localization | JSON resources, inheritance, extensions, and UI integration. | Reuse .NET localization. | Use `Microsoft.Extensions.Localization`; add a JSON resource provider only if tenant overrides require it. |

| Object to object mapping | Mapping abstraction with AutoMapper integration. | Do not adopt by default. | Prefer explicit mapping or System.Text.Json-based contracts; revisit only with a concrete consumer. |

| BLOB storing | Storage abstraction with memory, file system, database, and cloud providers. | Defer. | Add `Carcass.Storage` only when a consumer replaces the retired media packages. |

| Email, SMS, and text templating | Sender abstractions with template providers. | Defer. | Add `Carcass.Emailing` and `Carcass.Templating` after notifications become a roadmap priority. |

| Virtual file system, theming, and UI | Embedded files, UI themes, and bundled assets. | Reject. | Carcass is an infrastructure framework, not a UI platform; ASP.NET Core and frontend tooling own these concerns. |

| Auto REST APIs and dynamic clients | Convention-based controllers and generated client proxies. | Reject for core. | Keep API documentation in `Carcass.OpenApi`; application teams choose their own endpoint and client generation approach. |

| Application modules | Identity, SaaS, account, and payment modules. | Reject for now. | Carcass should stay modular infrastructure; application modules would expand scope and dependency risk. |

| CSRF and anti-forgery | Built-in ASP.NET Core integration. | Reuse ASP.NET Core. | Document and test the built-in pattern instead of storing another implementation. |

| Test infrastructure | Integrated test base classes and test modules. | Adopt minimal helpers. | Keep shared fakes and time helpers in `tests/Carcass.Testing`; publish a package only after stable consumer demand. |

| Data seeding | Ordered seed contributors with provider integration. | Defer. | Add seeding contracts when tenant provisioning and deployment workflows are designed. |



## Cross-Cutting Engineering Standards



- **Dependency policy:** `Carcass.Core` remains free of ASP.NET Core, Entity Framework Core, MongoDB, and third-party container dependencies.

- **Package policy:** Each new package needs one clear responsibility, a sibling README, XML documentation, a matching test project, and lock file updates.

- **Provider policy:** Provider packages depend on abstractions, never on each other; optional providers remain separate packages.

- **Tenant policy:** Caches, settings, features, event handlers, background jobs, metadata, and audit entries carry tenant scope explicitly.

- **Security policy:** Validation, authorization, CSRF, redaction, and rate limiting never disable safeguards to simplify a task.

- **Observability policy:** Every background path emits activity tags, structured logs, and metrics without logging secrets or request bodies.

- **Error policy:** `Result<T>` handles expected failures; exceptions handle contract violations; ProblemDetails is the HTTP boundary contract.

- **Compatibility policy:** v3.x changes are additive where possible; removals, renames, and dependency changes are reserved for a major release.

- **Testing policy:** Tests are deterministic, offline, tenant-safe, cancellation-aware, and cover failure paths as well as happy paths.

- **Documentation policy:** New concepts need a short quickstart, configuration reference, limitations section, and link from `docs/packages.md`.



## Delivery Plan and Acceptance Criteria



| Phase | Scope | Primary Packages | Exit Criteria |

| --- | --- | --- | --- |

| Phase 0: Baseline | Warning cleanup, per-source test projects, README restoration, and documentation tone cleanup. | All current packages and tests. | Solution restores in locked mode, style check passes, build has zero warnings, and all 414 tests pass. |

| Phase 1: Composition | Module graph, lifecycle hooks, assembly registration, and architecture tests. | `Carcass.Modularity`, `Carcass.Core`. | Multi-package sample initializes through modules; cycle and duplicate tests pass. |

| Phase 2: Async Platform | Tenant-aware cache, local event bus, outbox bridge, background jobs, and distributed lock contract. | `Carcass.Caching`, `Carcass.Events`, `Carcass.BackgroundJobs`, `Carcass.Data.Core`. | Integration event commits atomically with a session, dispatches through a hosted worker, and handles retries and duplicates. |

| Phase 3: SaaS Platform | Current user, permission definitions, policy integration, settings, features, validation, and tenant store caching. | `Carcass.Authorization`, `Carcass.Settings`, `Carcass.Features`, `Carcass.Validation`, `Carcass.Multitenancy.Core`, `Carcass.Http`. | Tenant-scoped authorization, settings, and feature checks work through DI and produce stable ProblemDetails responses. |

| Phase 4: Data Hardening | Ambient session scope, completion callbacks, `IDataFilter`, concurrency stamps, audit store, provider hooks, and MongoDb cleanup. | `Carcass.Data.Core`, `Carcass.Data.EntityFrameworkCore`, `Carcass.Data.MongoDb`. | Administrative cross-tenant operations are explicit and audited; both providers pass parity tests. |

| Phase 5: Ecosystem | Interactive OpenAPI UI, SignalR outbox bridge, storage, templating, emailing, and optional testing package. | `Carcass.OpenApi`, `Carcass.SignalR`, proposed P3 packages. | Each approved package ships with README, tests, documentation, and locked dependencies. |



## Open Decisions



1. **Module package boundary:** Should `Carcass.Modularity` be a new package or a namespace inside `Carcass.Core`?

2. **Cache dependency:** Is `Microsoft.Extensions.Caching.Abstractions` acceptable, or should `Carcass.Caching` define its own dependency-free contracts first?

3. **Hosting dependency:** Does `Carcass.BackgroundJobs` use `Microsoft.Extensions.Hosting.Abstractions` or a minimal internal worker abstraction?

4. **Event package boundary:** Should the outbox bridge live in `Carcass.Events`, `Carcass.Data.Core`, or a separate bridge package?

5. **Current user location:** Should `ICurrentUser` belong to `Carcass.Authorization` or `Carcass.Core`?

6. **Settings and features:** Are two packages justified, or should `Carcass.Features` be a namespace inside `Carcass.Settings`?

7. **MediatR removal:** Is removing `MediatR.Contracts` from `Carcass.Data.Core` approved for the next major release?

8. **Legacy Core APIs:** Are `DependencyStore`, `DependencyResolver`, and `DependencyDescriptorAttribute` still supported, or should they be removed in v4?

9. **Test support package:** Should `tests/Carcass.Testing` remain repository-only or become a published `Carcass.Testing` package?

10. **New project approval:** Each proposed source project requires approval before creation because it adds packaging, CI, documentation, and support surface.



## References



- [ABP Framework](https://abp.io/framework)

- [ABP Documentation](https://abp.io/docs/latest/)

- [ABP Modularity](https://abp.io/docs/latest/framework/architecture/modularity/basics)

- [ABP Multi-Tenancy](https://abp.io/docs/latest/framework/architecture/multi-tenancy)

- [ABP Unit of Work](https://abp.io/docs/latest/framework/architecture/domain-driven-design/unit-of-work)

- [ABP Event Bus](https://abp.io/docs/latest/framework/infrastructure/event-bus)

- [ABP Background Jobs](https://abp.io/docs/latest/framework/infrastructure/background-jobs)

- [ABP Caching](https://abp.io/docs/latest/framework/fundamentals/caching)

- [ABP Authorization](https://abp.io/docs/latest/framework/fundamentals/authorization)

- [ABP Features](https://abp.io/docs/latest/framework/infrastructure/features)

- [ABP Settings](https://abp.io/docs/latest/framework/infrastructure/settings)

- [ABP Validation](https://abp.io/docs/latest/framework/fundamentals/validation)

- [ABP Audit Logging](https://abp.io/docs/latest/framework/infrastructure/audit-logging)

- [ABP Data Filtering](https://abp.io/docs/latest/framework/infrastructure/data-filtering)

- [ABP Distributed Locking](https://abp.io/docs/latest/framework/infrastructure/distributed-locking)

- [Carcass Package Guide](docs/packages.md)

- [Carcass Getting Started](docs/getting-started.md)
