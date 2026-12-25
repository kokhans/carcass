# Carcass Backlog

## Backlog Rules

- Every item ships complete and in its final form; no placeholder interfaces, temporary compatibility layers, or partial implementations.
- Every item includes tests, XML documentation, updated sibling package documentation, and updated lock files when dependencies change.
- Every item closes only after the full verification command passes with zero warnings, zero style violations, and all tests green.
- New third-party runtime dependencies require explicit approval and must not enter core packages.
- Items remain ordered by dependency, but all items in this backlog belong to the same final product scope.

## Core and Extensions

- [x] **CB-001 Inventory and classify extension methods.**
      List every public extension method in `Carcass.Core.Extensions` with its class, signature, target type, behavior, and whether .NET 11 or a referenced Microsoft.Extensions library already provides the same behavior. Classify each method as keep, remove, or merge.
      **Acceptance:** every one of the 464 methods has a documented classification and rationale.

- [x] **CB-002 Remove duplicate and ambiguous extension methods.**
      Remove methods duplicated by .NET 11 or referenced Microsoft.Extensions APIs, merge overlapping overloads, and keep one class per file without partial extension files.
      **Acceptance:** duplicate methods are gone, remaining overloads have distinct behavior, tests cover retained behavior, and `Carcass.Core/README.md` matches the final method set.

- [x] **CB-003 Benchmark retained extension hot paths.**
      Add benchmark cases for retained string, date, collection, and numeric helpers before and after cleanup.
      **Acceptance:** retained hot paths have measured before and after results with no regression beyond the ten percent threshold.

- [x] **CB-004 Define and document `Result<T>` usage boundaries.**
      Document that `Result<T>` is used only for expected, recoverable failures where callers must branch on the outcome; keep normal return values and exceptions everywhere else. Audit samples, docs, and tests for forced `Result<T>` wrapping and remove it.
      **Acceptance:** one short guide and updated examples show appropriate and inappropriate uses of `Result<T>`.

## Domain Modeling

- [x] **CB-005 Add optional DDD primitives to `Carcass.Data.Core`.**
      Add entity, aggregate root, and value object primitives in `Carcass.Data.Core` with generic identity support, no mandatory base classes, no repository layer, and no persistence dependency. Support strongly typed identifiers as domain wrappers around the documented `Guid` event-store contract.
      **Acceptance:** domain models can define entities, aggregate roots, and value objects without provider dependencies, and equality and identity behavior are covered by tests.

- [x] **CB-006 Unify domain events across state-based and event-sourced models.**
      Align aggregate event collection with the existing domain event and event-sourcing contracts without duplicating event types or metadata concepts.
      **Acceptance:** state-based aggregates expose uncommitted domain events, event-sourced aggregates use the same event contract, and tests cover clearing and replay behavior.

## Event Sourcing

- [x] **CB-007 Add explicit event type registration and stable event names.**
      Add explicit event registration with stable event names and schema metadata, and remove assembly-qualified event names from replay.
      **Acceptance:** replay resolves events only through explicit registration, duplicate or missing names fail clearly, and tests cover renamed CLR event types.

- [x] **CB-008 Make event serialization source-generation and AOT friendly.**
      Replace reflection-based event type resolution with registration delegates and `System.Text.Json` source-generation support while keeping custom serializers behind `ISerializationProvider`.
      **Acceptance:** event replay contains no `Type.GetType` or assembly-qualified lookup, and serializer tests cover source-generated and custom providers.

- [x] **CB-009 Connect event upgraders to aggregate replay.**
      Apply registered upgrader chains when loading historical events, support multi-step upgrades, and preserve the original event identity.
      **Acceptance:** old event schemas load into current aggregates, multi-step upgrades pass, and missing or failing upgraders produce clear errors.

- [x] **CB-010 Populate and persist complete event metadata.**
      Populate event identifier, aggregate type, aggregate identifier, version, timestamp through `TimeProvider`, tenant, correlation, and casing metadata automatically, then persist and read the same fields through Entity Framework Core and MongoDB.
      **Acceptance:** both providers round-trip all metadata fields and tests cover missing accessors without leaking tenant or correlation state.

- [x] **CB-011 Make snapshot policies opt-in and configurable.**
      Replace every-save snapshot writes with a documented opt-in policy, retain tail replay from the snapshot version, and validate snapshot version compatibility.
      **Acceptance:** snapshot disabled, interval, and explicit policies behave correctly and snapshot plus tail replay passes for both providers.

- [x] **CB-012 Enrich concurrency failure details.**
      Include aggregate type, aggregate identifier, expected version, and actual version in event stream concurrency failures.
      **Acceptance:** concurrent writes produce deterministic, inspectable conflict errors in both providers.

- [x] **CB-013 Verify atomic event append and outbox enqueue.**
      Prove that one provider transaction can append aggregate events and enqueue outbox messages together, and cover rollback when either operation fails.
      **Acceptance:** committed transactions persist both records, failed transactions persist neither record, and tests exist for Entity Framework Core and MongoDB providers.

- [x] **CB-014 Document and verify provider event history queries and indexes.**
      Define the supported history read patterns for Entity Framework Core and MongoDB, verify indexes required for aggregate history reads, and document provider-specific behavior.
      **Acceptance:** both providers have query tests, documented index requirements, and no hidden full-scan requirement for standard history reads.

- [x] **CB-015 Consolidate `MongoDbSession` implementation.**
      Replace the `MongoDbSession` partial files with one cohesive type or explicit collaborators that do not require partial declarations.
      **Acceptance:** behavior remains unchanged, all Mongo session tests pass, and no partial session files remain.

## Sessions, Outbox, Inbox, and HTTP

- [x] **CB-016 Add end-to-end session, outbox, and inbox examples and tests.**
      Cover explicit session transactions, transactional outbox enqueue, outbox batch processing, retries, and inbox idempotency with provider integration tests and a runnable example.
      **Acceptance:** one end-to-end test proves state change and outbox persistence are atomic, duplicate delivery runs once, and failures retry with recorded metadata.

- [x] **CB-017 Add .NET 11 async validation endpoint helper.**
      Build a small `Carcass.Http` endpoint validation helper using .NET 11 asynchronous DataAnnotations support without adding a validation framework dependency.
      **Acceptance:** sync and async validation failures return consistent validation results and tests cover cancellation and multiple validation errors.

- [x] **CB-018 Map validation and domain failures to `ProblemDetails`.**
      Map validation failures and unhandled exceptions to stable `ProblemDetails` responses. Map `Result<T>` only when a handler explicitly returns it; never require `Result<T>` for every endpoint.
      **Acceptance:** HTTP tests cover validation failure, expected domain failure, unexpected exception, and successful responses with stable status codes and problem shapes.

- [x] **CB-019 Add OpenAPI schemas and examples for validation and domain failures.**
      Extend `Carcass.OpenApi` with reusable validation problem and error examples that match the HTTP mapping.
      **Acceptance:** generated documents include validation and domain failure schemas and examples for affected endpoints.

- [x] **CB-020 Propagate tenant, user, and correlation metadata across flows.**
      Verify one consistent path that captures and restores tenant, user, and correlation context through HTTP requests, events, outbox messages, audit entries, and background processing.
      **Acceptance:** tests cover missing context, nested scopes, concurrent requests, and background restoration without cross-tenant leakage.

## Observability

- [x] **CB-021 Standardize `ActivitySource` and `Meter` names and tags.**
      Define shared names, versions, and tag keys for HTTP, data providers, event appends, outbox processing, and inbox handling.
      **Acceptance:** instrumentation uses only documented names and tags, and tests assert emitted activity spans and metrics.

- [x] **CB-022 Add event sourcing, outbox, and inbox metrics.**
      Add counters and histograms for event append duration, event count, outbox backlog, retry count, inbox duplicates, and handler duration.
      **Acceptance:** metrics emit with expected tags and values, and failures increment failure counters.

- [x] **CB-023 Add storage and outbox health checks.**
      Add readiness and liveness health signals for storage connectivity and outbox backlog thresholds.
      **Acceptance:** healthy, degraded, and unhealthy states have deterministic tests and documented thresholds.

- [x] **CB-024 Enrich logging scopes with trace, tenant, user, and correlation metadata.**
      Extend logging scope enrichment through existing accessors and redaction rules without logging payloads or secrets.
      **Acceptance:** logs contain expected correlation fields, redaction tests pass, and no sensitive values appear in output.

## Performance, AOT, and Dependency Discipline

- [x] **CB-025 Create the dependency-free benchmark console project.**
      Add a `benchmarks/` console project using Release builds, warmups, deterministic inputs, multiple iterations, and `GC.GetAllocatedBytesForCurrentThread`. Measure event serialization, event append and load, snapshot plus tail replay, upcasting, concurrency conflicts, outbox batch processing, inbox handling, session transaction overhead, extension hot paths, and startup registration time.
      **Acceptance:** every workload runs from one command, results are recorded in documentation, and changes compare against the ten percent threshold.

- [x] **CB-026 Add AOT and trimming smoke verification.**
      Add a minimal sample or test project that publishes with trimming and AOT checks and exercises event registration, serialization, dependency injection, and minimal API endpoints.
      **Acceptance:** the smoke target builds cleanly with no trimming warnings and runs the core scenario.

- [x] **CB-027 Add dependency and architecture guard tests.**
      Add tests that enforce allowed package dependencies, forbid provider-to-provider dependencies, and forbid unapproved third-party runtime dependencies in core packages.
      **Acceptance:** adding a forbidden reference fails the guard test with a clear diagnostic.

## Documentation and Samples

- [x] **CB-028 Add a runnable sample application.**
      Build one sample using DDD primitives, optional event sourcing, explicit CQRS handlers, minimal APIs, validation, transactional outbox processing, and xUnit plus Shouldly Given/When/Then tests.
      **Acceptance:** the sample builds and passes tests in CI with no external services.

- [x] **CB-029 Document BDD practice with xUnit, Shouldly, and optional external tools.**
      Add domain and event-sourcing behavior examples using Given/When/Then naming and document how teams can layer Reqnroll or another Cucumber-compatible tool without adding a Carcass dependency.
      **Acceptance:** guide and examples show one domain scenario and one event-sourcing scenario, and no test-framework package is published by Carcass.

- [x] **CB-030 Document CQRS boundaries and explicit handlers.**
      Explain write and read responsibilities and show an explicit application handler called directly by a minimal API endpoint with no dispatcher or reflection.
      **Acceptance:** guide and sample contain one command flow and one query flow using Carcass building blocks directly.

- [x] **CB-031 Document event sourcing contracts and operations.**
      Explain aggregate events, explicit event registration, upcasting, snapshots, optimistic concurrency, and provider transaction behavior.
      **Acceptance:** guide matches the final APIs and points to the sample application behavior.

- [x] **CB-032 Document sessions, transactions, outbox, and inbox.**
      Explain explicit session boundaries, atomic event and outbox writes, processor hosting with standard .NET services, retries, and inbox idempotency.
      **Acceptance:** guide includes one complete success path and one complete failure and retry path.

- [x] **CB-033 Document performance measurement and benchmark results.**
      Document the benchmark workloads, methodology, initial and current results, and the ten percent regression rule.
      **Acceptance:** documentation is updated from actual benchmark output and contains no unmeasured claims.

- [x] **CB-034 Add a package dependency map and block selection guide.**
      Document which packages are required for each application shape, which packages are optional, and which dependencies stay provider-specific.
      **Acceptance:** every current package appears in the map with its dependency direction and selection guidance.

- [x] **CB-035 Document no-framework boundaries.**
      Explain why Carcass does not provide a BDD runner, command dispatcher, projection daemon, stream identifier engine, or application modules, and show the application-owned alternatives.
      **Acceptance:** documentation covers BDD, CQRS dispatch, projection hosting, and event store limits with concrete examples.

- [x] **CB-036 Complete the documentation sweep after API changes.**
      Update every affected sibling package `README.md`, `docs/packages.md`, and XML documentation after extension cleanup, domain primitives, event sourcing changes, HTTP validation, and observability work complete.
      **Acceptance:** documentation builds without broken links, all public changes are documented, and package READMEs match final behavior.

## Excluded from This Backlog

- `Carcass.Metadata` durable storage, TTL, and versioning work without a concrete application requirement.
- `Carcass.SignalR` distributed connection tracking, backplane, and hosted outbox bridge work without a concrete application requirement.
- Module kernels, plugin loaders, containers, mediators, dispatchers, BDD runners, projection daemons, subscription engines, global event positions, generic stream identifiers, brokers, UI frameworks, code generators, and application modules.
