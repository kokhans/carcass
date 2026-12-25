# Carcass Framework Plan

## Design Rules

- **Building blocks only:** Each package solves one infrastructure or modeling concern, and applications compose packages through standard .NET hosting, `IServiceCollection`, `IConfiguration`, and minimal APIs.
- **No platform layer:** Carcass does not add a module kernel, application shell, UI framework, code generator, CLI, auto-controller layer, or container replacement.
- **Pay for what you use:** Each feature remains independently installable, and removing a package leaves no unexpected runtime coupling.
- **Architecture neutral:** Building blocks work in layered DDD, vertical-slice, modular monolith, and microservice codebases, and Carcass does not prescribe an application folder structure.
- **Small public API:** Every block exposes one registration call and one obvious path for common tasks; advanced features stay opt-in, and base classes never become mandatory.
- **Easy to connect and extend:** Registration uses standard dependency injection lifetimes, `TryAdd`, validated options, and existing .NET hosting abstractions; extension points exist only at real provider boundaries.
- **Standard .NET first:** Target `net11.0`, use `System.Text.Json` source generation, `TimeProvider`, async validation, `ProblemDetails`, OpenAPI, OpenTelemetry, and AOT-friendly patterns.
- **Fast by design:** Request paths contain no runtime reflection, assembly scanning, proxy generation, or dynamic code generation; metadata is resolved once at registration.
- **Dependency discipline:** Core packages add no third-party runtime dependencies; optional providers carry their own SDK dependencies, and every new dependency requires explicit approval.
- **Result is not a universal return type:** Use `Result<T>` only where an expected, recoverable failure is part of the method contract and callers must branch on the outcome; otherwise return normal values and use exceptions for invalid arguments, broken contracts, and unexpected infrastructure failures.
- **Final quality only:** Every work item lands complete and in its final form; no placeholder interfaces, temporary compatibility layers, partial implementations, or release-stage compromises.
- **Explicit compatibility rule:** Existing public APIs remain stable except extension methods that duplicate .NET 11 or referenced Microsoft.Extensions APIs; those duplicates are removed after an approved audit.

## Concepts and Carcass Boundaries

### Domain-Driven Design

DDD puts business language and invariants at the center. Entities have identity, value objects are immutable values with structural equality, aggregates protect invariants inside one consistency boundary, and domain events describe business facts that already happened.

Carcass supports DDD with small optional primitives in `Carcass.Data.Core`: entity and aggregate root contracts, value object support, the shared domain event contract, existing entity constraints such as audit and tenant contracts, specifications, and provider-neutral session contracts. Carcass does not generate domain models, force base classes, prescribe layers, or provide a generic repository layer. Plain classes and records remain valid domain models, and persistence stays behind explicit application code and provider contracts.

### Behavior-Driven Development

BDD is a collaboration and testing practice built on concrete examples: discovery through examples, formulation of shared behavior, and automation through executable Given/When/Then checks. xUnit and Shouldly already handle test execution and assertions, and teams choose their own acceptance-test format, such as Gherkin with Reqnroll or another Cucumber-compatible tool.

Carcass does not ship a BDD framework, scenario DSL, or test runner package. Carcass keeps behavior testable through interfaces, provider-neutral contracts, injected `TimeProvider`, and accessor abstractions. Repository tests use Given/When/Then naming and Shouldly assertions, and examples document the practice. Acceptance-test tooling chosen by an application team stays outside Carcass.

### CQRS

CQRS separates state-changing commands from read queries. The write side protects invariants and records facts; the read side returns shapes optimized for callers and reporting. CQRS is an architectural boundary, not a command dispatcher requirement.

Carcass does not add `ICommandHandler`, `IQueryHandler`, dispatchers, pipelines, or a mediator abstraction. Applications write explicit handlers, application services, or minimal API endpoints and call domain behavior directly. Carcass supplies building blocks around that work: provider-neutral sessions and transactions, specifications for queries, audit and tenant contracts, outbox and inbox records for integration, event sourcing contracts for event-driven writes, and `Result<T>` when a handler chooses to return an expected failure.

### Event Sourcing

Event sourcing stores business facts as the source of truth and rebuilds aggregate state by applying those events. It provides a complete history, explicit business transitions, and natural integration points through domain events. Event sourcing is a domain choice, not a default for every bounded context.

Carcass supplies event sourcing primitives in `Carcass.Data.Core` and provider implementations in Entity Framework Core and MongoDB: an event-sourced aggregate base, a domain event marker, an event store contract with optimistic concurrency, a repository that loads aggregates from events plus optional snapshots, snapshot and checkpoint stores, and event upgrader contracts. Carcass deliberately does not implement database-engine features such as projection daemons, subscription engines, global event positions, dynamic consistency boundaries, or generic stream identifier systems. Applications own read-model projections and scheduling; providers expose the queries their storage supports; Carcass keeps the contracts small and storage-neutral.

### Transactional Outbox and Inbox

The outbox keeps an application change and its integration message in the same transaction; the inbox makes consumer handling idempotent. Carcass provides outbox and inbox contracts, in-memory implementations, and a batch processor. It does not provide a background job platform or distributed broker; applications host the processor with standard .NET services and choose their transport separately.

## Gaps

| Area | Gaps |
| --- | --- |
| Domain modeling | `Carcass.Data.Core` has entity contracts and event sourcing, but lacks small state-based entity, aggregate root, value object, and shared domain event primitives. `Result<T>` guidance is missing, which encourages overuse instead of selective use. |
| BDD practice | Tests follow Given/When/Then naming, but there are no documented examples that show domain behavior, event-sourcing behavior, and acceptance flows with xUnit, Shouldly, and an optional Cucumber-compatible tool. |
| CQRS boundaries | The repository has no concise explanation of which Carcass blocks support write and read paths, and no examples show explicit application handlers without a dispatcher framework. |
| Event sourcing | Loading uses `Type.GetType` and assembly-qualified event names; there is no explicit event type registry, stable event name mapping, or source-generation-friendly serialization. Upgrader contracts are not connected to aggregate replay. Event metadata is incomplete, snapshots are written on every save when configured, and concurrency failures lack rich details. Event append and outbox writes are not covered by an end-to-end atomic transaction test. |
| Sessions and outbox | Session composition is explicit and correct, but outbox processing, inbox idempotency, and provider transaction integration lack complete examples and provider-level verification. |
| Data providers | Event metadata fields are not populated consistently across Entity Framework Core and MongoDB. Provider indexes and event lookup patterns for history reads are not documented or verified. `MongoDbSession` is split across partial files. |
| Multitenancy | Event metadata, outbox messages, audit records, and background processing do not have one verified path that captures and restores tenant and correlation context. |
| HTTP and API contracts | There is no reusable validation flow that uses .NET 11 asynchronous validation, no standard `ProblemDetails` mapping for validation failures, and no OpenAPI examples for validation and domain failures. Existing middleware maps exceptions, but the complete contract is undocumented. |
| Observability | Packages do not share one `ActivitySource` and `Meter` naming convention. Event appends, outbox processing, inbox handling, and HTTP request outcomes lack consistent traces, metrics, and health signals. |
| Performance and AOT | There is no benchmark project, no performance budget, no AOT or trimming smoke test, and no dependency guard. Event replay uses reflection, serialization lacks source-generation coverage, and hot-path allocation costs are unmeasured. |
| Extensions | The 464 extension methods in 35 classes have not been audited against .NET 11 and the Microsoft.Extensions libraries already referenced by Carcass. Duplicate methods add surface area and ambiguity. |
| Developer experience | There are no runnable samples, no guides for DDD, BDD, CQRS, event sourcing, transactions, or `Result<T>` usage, and no package dependency map. |
| Lower-priority packages | `Carcass.Metadata` remains an in-memory metadata store, and `Carcass.SignalR` connection tracking and metrics remain process-local. Both are usable building blocks, and neither has a concrete requirement for additional infrastructure. |

## Decisions

1. **Domain primitives stay in `Carcass.Data.Core`:** There is no separate domain package. `Carcass.Data.Core` already owns entity contracts, domain events, specifications, audit and tenant contracts, and event sourcing. Keeping primitives there avoids splitting DDD concepts across packages and avoids another install step for consumers.
2. **No testing package and no BDD DSL:** xUnit and Shouldly already cover execution and assertions, while teams may choose Reqnroll, Cucumber, or another tool. Carcass keeps its contracts testable and documents Given/When/Then examples; it does not publish a test framework. Existing shared fakes stay in `tests/Carcass.Testing` only because multiple test projects reuse them, and that project is never packed or published.
3. **No application handler package:** Carcass does not define command or query handler contracts, dispatchers, or pipelines. CQRS is achieved by explicit application services, handlers, or minimal API endpoints using the domain, session, specification, outbox, and event-sourcing primitives directly. An endpoint injects `CancelOrderHandler` and calls `HandleAsync` directly; no dispatcher lookup, reflection, or pipeline sits between the endpoint and the handler. This removes a layer of indirection and avoids forcing every application into one dispatch style.
4. **Projection hosting stays application-owned:** Carcass provides event storage, snapshots, checkpoints, and event contracts, but no projection daemon or lifecycle engine. Three options were evaluated:
   - **Core projection engine:** consistent across providers, but adds hosting state and a lowest-common-denominator model to `Carcass.Data.Core`, which turns a building block into an application runtime.
   - **Provider projection engine:** allows provider-specific queries and transactions, but duplicates behavior across Entity Framework Core and MongoDB and makes provider replacement harder.
   - **Application-owned projections:** keeps Carcass small and explicit; the application reads events through its provider, updates read models, and saves checkpoints through `ICheckpointRepository`. The trade-off is application-owned polling and recovery code.

   The application-owned option is selected. Example shape:

   ```csharp
   public sealed class OrderReadModelWorker(
       IServiceScopeFactory scopeFactory,
       TimeProvider timeProvider
   ) : BackgroundService
   {
       protected override async Task ExecuteAsync(CancellationToken stoppingToken)
       {
           while (!stoppingToken.IsCancellationRequested)
           {
               await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
               await OrderProjection.RunOnceAsync(scope.ServiceProvider, stoppingToken);
               await Task.Delay(TimeSpan.FromSeconds(1), timeProvider, stoppingToken);
           }
       }
   }
   ```

5. **No stream identity abstraction:** Event-sourced aggregates keep the existing `Guid` identity in the event store contract. Strongly typed identifiers are domain wrappers around that identity. Carcass does not add generic stream keys, global positions, projection daemons, or database-engine concepts.
6. **Benchmarks are explicit and dependency-free:** A release-mode benchmark console project measures event serialization, event append and load, snapshot plus tail replay, upcasting, optimistic concurrency, outbox enqueue and processing, inbox handling, session transactions, extension method hot paths, and registration time. Each benchmark uses warmups, multiple iterations, a fixed `TimeProvider` where applicable, and allocation measurements through `GC.GetAllocatedBytesForCurrentThread`. Results are recorded in documentation and compared before and after changes with a ten percent regression threshold.
7. **No further `Carcass.Metadata` or `Carcass.SignalR` work is scheduled:** Metadata stays an in-memory building block unless an application needs a durable store, and SignalR stays process-local unless an application needs a shared connection tracker or backplane. Both remain stable and outside this plan.

## Work Items

### 1. Audit and Remove Duplicate Extension Methods

- Inventory all 464 extension methods under `Carcass.Core.Extensions`.
- Compare each method with .NET 11 APIs and the referenced Microsoft.Extensions libraries.
- Remove methods that duplicate existing platform behavior or add no clear value over a direct call.
- Consolidate ambiguous overloads and keep one class per file with no partial extension files.
- Update tests, XML documentation, and `Carcass.Core/README.md` to reflect the final method set.
- Benchmark retained hot-path helpers to detect regressions.
- Acceptance: a complete audit record exists, duplicate methods are removed, documentation matches the final API, and all tests pass.

### 2. Add Optional DDD Primitives to `Carcass.Data.Core`

- Add small optional primitives for entities, aggregate roots, value objects, and domain events in `Carcass.Data.Core` namespaces alongside existing entity and event contracts.
- Keep plain classes and records supported; no mandatory base classes, no generic repository layer, and no persistence dependency.
- Keep aggregate identity generic in the domain primitive while event-sourced storage retains the documented `Guid` contract.
- Align domain event collection on aggregates with the existing event-sourcing contract without duplicating event types.
- Document `Result<T>` usage rules and add examples showing expected domain outcomes versus exceptions and normal return values.
- Acceptance: domain models can use entities, value objects, and domain events without provider dependencies, and documentation explains when `Result<T>` is appropriate.

### 3. Harden Event Sourcing Contracts and Providers

- Add explicit event type registration with stable event names and serializer delegates; remove assembly-qualified name lookup and `Type.GetType` from replay.
- Wire the existing event upgrader contracts into aggregate replay and test multi-step event upgrades.
- Populate event metadata consistently from `TimeProvider`, tenant, correlation, and payload data; persist and read metadata through Entity Framework Core and MongoDB.
- Make snapshots opt-in through a documented policy instead of writing on every save; verify snapshot plus tail replay and snapshot version checks.
- Enrich concurrency failures with expected version and actual version details.
- Verify that one provider transaction can append events and enqueue outbox messages atomically, and cover the failure path.
- Consolidate `MongoDbSession` partial files into one cohesive type or explicit collaborators.
- Keep the event store contract simple: append events with expected version, load events from a version, and apply snapshots; do not add stream engines, projection daemons, subscription engines, or global positions.
- Acceptance: event round-trip, upcasting, metadata, snapshot policy, optimistic concurrency, and atomic outbox behavior pass in both relational and document providers, and replay contains no reflection type lookup.

### 4. Complete Session, Outbox, Inbox, and HTTP Flows

- Add end-to-end examples and tests for explicit session transactions, transactional outbox enqueue, outbox batch processing, and inbox idempotency.
- Use .NET 11 asynchronous DataAnnotations validation in a small endpoint validation helper under `Carcass.Http`.
- Map validation failures and unhandled exceptions to stable `ProblemDetails`; map `Result<T>` only when a handler explicitly chooses to return it.
- Add OpenAPI examples and schemas for validation failures and domain failures without forcing `Result<T>` on every endpoint.
- Capture tenant, user, and correlation metadata in event, outbox, audit, and HTTP flows through existing accessors.
- Acceptance: a minimal API feature can validate input, execute a command inside a session, persist an aggregate with outbox data, process the outbox idempotently, and return consistent `ProblemDetails` on failure.

### 5. Standardize Observability

- Define consistent `ActivitySource` and `Meter` names and tags across `Carcass.Http`, data providers, event appends, outbox processing, and inbox handling.
- Add counters and histograms for event append duration, event count, outbox backlog, retry count, inbox duplicates, and handler duration.
- Add health checks for storage connectivity and outbox backlog.
- Enrich logging scopes with trace, correlation, tenant, and user metadata without logging payloads or secrets.
- Acceptance: one request and one background outbox cycle emit consistent traces, metrics, health signals, and redacted logs.

### 6. Add Benchmarks and AOT Verification

- Add a `benchmarks/` console project with no runtime third-party dependency.
- Measure event serialization, event append and load, snapshot plus tail replay, upcasting, concurrency conflicts, outbox batch processing, inbox handling, session transaction overhead, extension hot paths, and startup registration time.
- Use Release builds, warmups, deterministic inputs, and allocation measurement through `GC.GetAllocatedBytesForCurrentThread`.
- Record benchmark results and thresholds in documentation and compare changes against the ten percent regression threshold.
- Add a minimal AOT and trimming smoke sample and verify event registry, serialization, and dependency injection paths produce no trimming warnings.
- Add architecture tests that enforce allowed package dependencies, no provider-to-provider references, and no third-party runtime dependencies in core packages.
- Acceptance: benchmarks build and run, AOT smoke sample builds cleanly, and dependency guard tests fail on unapproved package references.

### 7. Document and Demonstrate the Final Shape

- Add one runnable sample application that uses DDD primitives, optional event sourcing, explicit CQRS handlers, minimal APIs, validation, outbox processing, and xUnit plus Shouldly Given/When/Then tests.
- Add concise guides for DDD, BDD, CQRS, event sourcing, `Result<T>` usage, transactions, and performance measurement.
- Add a package dependency map and a short guide for choosing blocks without adding unused packages.
- Explain the no-framework boundaries for BDD, CQRS dispatch, and projection hosting so consumers know they can use their preferred tools.
- Acceptance: the sample builds and passes tests in CI, documentation matches the final APIs, and every new behavior has an executable example.

## Excluded Scope

- Module kernels, plugin systems, runtime assembly scanning, and container replacements.
- Command and query dispatchers, mediator abstractions, pipelines, and auto-registration magic.
- BDD runners, scenario DSLs, and test-framework wrappers.
- Projection daemons, subscription engines, global event positions, stream identifier engines, and distributed event brokers.
- Auto-generated REST controllers, dynamic client proxies, UI themes, virtual file systems, and code generators.
- Application modules such as identity, permissions, feature management, settings, billing, and SaaS administration.
- New work on `Carcass.Metadata` and `Carcass.SignalR` without a concrete application requirement.

## Completion Criteria

- **Simplicity:** Every package remains independently usable with one obvious registration call and no mandatory base class or hidden convention.
- **Performance:** Hot paths contain no reflection or dynamic code generation, benchmarks cover new runtime behavior, and no change exceeds the agreed regression threshold.
- **Correctness:** Every new or changed behavior has happy-path, failure-path, cancellation, concurrency, retry, and tenant-isolation coverage where applicable.
- **Dependencies:** No third-party runtime dependency enters a core package, and dependency guards enforce package boundaries.
- **Documentation:** Every changed API has XML documentation, an updated sibling `README.md`, and a guide or sample demonstrating the final usage.
- **Compatibility:** Only duplicate extension methods are removed under the explicit cleanup rule; all other public APIs remain stable.
