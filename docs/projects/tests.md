# Tests

The repository uses xUnit, Shouldly, and NSubstitute. Test projects mirror the source layout and run offline. Provider integration tests use SQLite in-memory connections or in-memory MongoDB fakes.

## Test Projects

| Project                                            | Coverage                                                                                                             |
| -------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------- |
| `tests/Carcass.Core.UnitTests`                     | Result, accessors, serialization, notifications, extensions, dependency guards, dependency store, service locator    |
| `tests/Carcass.Http.UnitTests`                     | Validation helper, ProblemDetails mapping, HTTP identity, headers, middleware, telemetry                             |
| `tests/Carcass.Logging.UnitTests`                  | Adapters, redaction, scope enrichment                                                                                |
| `tests/Carcass.Metadata.UnitTests`                 | Metadata store, validation, tenant isolation, ad-hoc strategies                                                      |
| `tests/Carcass.OpenApi.UnitTests`                  | Document generation, schemas, failure responses, UI, multi-document routes                                           |
| `tests/Carcass.SignalR.UnitTests`                  | Targeting, envelopes, validation, error mapping, outbox dispatch, metrics                                            |
| `tests/Carcass.Multitenancy.Core.UnitTests`        | Accessor, scopes, stores, providers, options                                                                         |
| `tests/Carcass.Multitenancy.AspNetCore.UnitTests`  | Resolution strategies, middleware, strictness, request feature                                                       |
| `tests/Carcass.Data.Core.UnitTests`                | Domain primitives, event sourcing registry/upgraders/snapshots/repository, outbox/inbox, telemetry, health, sessions |
| `tests/Carcass.Data.EntityFrameworkCore.UnitTests` | Tenant isolation, audit, soft delete, event sourcing, outbox, inbox, health, model indexes, atomic transactions      |
| `tests/Carcass.Data.MongoDb.UnitTests`             | Session behavior, tenant isolation, audit, event sourcing, snapshots, outbox, inbox, indexes, health                 |
| `tests/Carcass.Sample.Orders.UnitTests`            | Domain behavior and SQLite end-to-end order flow                                                                     |
| `tests/Carcass.Testing`                            | Shared test accessors and fakes, not packed                                                                          |

## Dependency Guards

`tests/Carcass.Core.UnitTests/DependencyGuardTests.cs` enforces:

- Allowed package prefixes only.
- `Carcass.Core` has no Carcass project references.
- EF Core and MongoDB providers do not reference each other.
- HTTP, logging, and metadata do not reference `Carcass.Data.Core`.
- Every source project has a sibling `README.md`.
- Event sourcing source contains no `Type.GetType` or `AssemblyQualifiedName`.
- Disallowed framework packages are absent from `Directory.Packages.props`.

## Naming and Assertions

Tests follow `Given..._When..._Then...` naming and use Shouldly assertions. Cover the happy path, failure path, cancellation, concurrency, retry, tenant isolation, and boundary values where applicable.

```csharp
[Fact]
public async Task GivenRepository_WhenStoreReportsConflict_ThenExceptionShouldExposeDetails()
{
    EventStreamConcurrencyException exception = await Should.ThrowAsync<EventStreamConcurrencyException>(
        () => repository.SaveAggregateAsync(aggregate)
    );

    exception.AggregateType.ShouldBe(nameof(Order));
    exception.ExpectedVersion.ShouldBe(-1);
    exception.ActualVersion.ShouldBe(0);
}
```

## Provider Integration Tests

EF Core tests create a `SqliteConnection` with `Data Source=:memory:`, open it, register a `DbContext` with `UseSqlite(connection)`, call `EnsureCreatedAsync`, and execute the scenario. The connection stays open for the test lifetime.

MongoDB tests use `InMemoryMongoSession` and fake collection/cursor behavior. The fake session shares backing lists so mutations and predicates behave like the real session for test scenarios.

## Test Rules

- Tests are deterministic and independent of execution order.
- External services are replaced at the boundary.
- Do not use `Thread.Sleep`.
- Reset static state such as `ServiceProviderLocator.Reset()`.
- Never skip, delete, or weaken tests to make a change pass.
- Add a regression test before fixing a bug.
- Keep assertions meaningful: assert observable state, metadata, status, and error content.

## Commands

```bash
dotnet restore Carcass.slnx --locked-mode
dotnet format style Carcass.slnx --verify-no-changes --no-restore
dotnet build Carcass.slnx -c Release --no-restore
dotnet test Carcass.slnx -c Release --no-build
```

Run a single project when iterating:

```bash
dotnet test tests/Data/Carcass.Data.Core.UnitTests/Carcass.Data.Core.UnitTests.csproj -c Release
```

