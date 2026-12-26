# Result Usage

`Result<T>` represents an expected, recoverable failure that callers branch on.

## Use Result

- Use `Result<T>` when a caller must inspect a failure reason or exception as a normal outcome.
- Use `Result<T>` at an application or HTTP boundary that explicitly maps failures to responses.
- Use `Result<T>.Map`, `Result<T>.Bind`, and `Result<T>.Match` to compose and consume results.
- Use `ResultExecutor.ExecuteAsync` only when a boundary intentionally converts exceptions into a failure result.

## Do Not Use Result

- Do not use `Result<T>` for ordinary values or successful domain state.
- Do not use `Result<T>` for programming errors, argument verification, or invariant violations.
- Do not wrap every handler, repository method, or endpoint in `Result<T>`.
- Do not use `ResultExecutor.ExecuteAsync` as a default exception-swallowing pipeline.

## Boundaries

- Domain methods throw for invariant violations and return domain values for normal outcomes.
- Application handlers return normal values unless the caller must branch on an expected failure.
- HTTP validation failures and unhandled exceptions use `ProblemDetails` and status codes.
- Data, multitenancy, logging, OpenAPI, and SignalR public APIs do not force `Result<T>`.
- `Result<T>` appears only in `Carcass.Core`, `Carcass.Http` result mapping, and OpenAPI schema conventions.

## Decision Matrix

| Situation                                | Use                                         | Example                                              |
| ---------------------------------------- | ------------------------------------------- | ---------------------------------------------------- |
| Operation succeeded with a value         | Normal return value                         | `Task<OrderView> LoadAsync(...)`                     |
| Expected failure is part of the contract | `Result<T>`                                 | `Result<OrderView> TryLoadAsync(...)`                |
| Caller must branch on failure reason     | `Result<T>`                                 | API endpoint returning a controlled problem response |
| Input argument is invalid                | Guard exception                             | `ArgumentNullException`, `ArgumentException`         |
| Domain invariant is violated             | `DomainException`                           | `orders.invalid-state`                               |
| Resource is missing on a query contract  | `null` or `DomainException` with `NotFound` | `OrderView?` or `DomainFailureKind.NotFound`         |
| Infrastructure failure                   | Exception                                   | database unavailable, timeout, serialization failure |
| Cancellation                             | `OperationCanceledException`                | propagated cancellation token                        |
| Unexpected programming bug               | Exception                                   | invalid operation, null reference, broken invariant  |

## Creating Results

```csharp
using Carcass.Core;

Result<OrderView> success = Result<OrderView>.Success(view);
Result<OrderView> expectedFailure = Result<OrderView>.Fail(
    failureReason: "Order was not found.",
    failureType: typeof(OrderView),
    failureData: new {OrderId = orderId}
);
```

`Fail` requires either a failure exception or a non-empty failure reason. The base exception message supplies the failure reason when only an exception is provided.

Non-generic `Result` represents operations without a payload:

```csharp
Result result = Result.Success();
Result failed = Result.Fail(failureReason: "The operation was rejected.");
```

## Composing Results

```csharp
Result<OrderSummary> summary = await LoadOrderAsync(orderId)
    .Map(order => new OrderSummary(order.Id, order.Status))
    .Bind(summary => ValidateSummaryAsync(summary, cancellationToken));
```

- `Map` transforms a successful payload and preserves failure details.
- `Bind` chains another result-returning operation and preserves failure details.
- `Match` converts success and failure branches to a single result.
- `Map` and `Bind` catch mapper and binder exceptions and return a failed result.

## HTTP Boundary

`Result<T>.ToHttpResult()` maps a result to an HTTP response:

```csharp
using Carcass.Http.Results;

public Task<IResult> GetOrderAsync(Guid orderId, GetOrderHandler handler, CancellationToken cancellationToken) =>
    handler.HandleAsync(orderId, cancellationToken).ToHttpResult();
```

Status selection:

- Successful result: HTTP 200 with JSON payload.
- Failed result with `FailureException`: `CarcassProblemDetailsFactory.MapStatusCode` selects the status.
- Failed result with only a reason: HTTP 400 with `application/problem+json`.
- Problem response includes `traceId` and `correlationId` when available.

`Result<T>` is optional at the endpoint boundary. Endpoints that use explicit handler return types can return `Results.Ok`, `Results.NotFound`, `Results.Created`, or throw `DomainException` instead.

## ResultExecutor

`ResultExecutor.ExecuteAsync` converts an async operation into `Result<T>`:

```csharp
Result<string> result = await ResultExecutor.ExecuteAsync(
    cancellationToken => LoadValueAsync(cancellationToken),
    cancellationToken
);
```

Use it only at a boundary that intentionally wants exceptions represented as failed results. `ResultExecutor` propagates `OperationCanceledException`; it does not swallow cancellation.

Do not use `ResultExecutor` as a blanket wrapper around every HTTP endpoint or service method. It hides exception types and encourages callers to treat every infrastructure failure as a business result.

## Anti-Patterns

- **Universal result return type:** every repository, handler, and service returns `Result<T>` even when failures are unexpected.
- **Exception-to-result conversion inside domain:** domain methods return `Result<T>` for invariant violations instead of throwing `DomainException`.
- **Ignored failure state:** callers access `Payload` without checking `IsSuccess`.
- **Failure reason as control flow:** parsing human-readable text to determine status or behavior.
- **Catching infrastructure errors in handlers:** converting database failures into `Result.Fail` when they should reach middleware and logs.
- **Using Result for HTTP validation:** request validation failures should use validation helpers and `ProblemDetails`.

## Checklist

- The method contract documents whether failure is expected and recoverable.
- Callers inspect `IsSuccess` or use `Match`.
- Failure codes and reasons are stable and safe to show to callers.
- Cancellation is propagated.
- Domain invariants throw `DomainException`.
- Unexpected exceptions are logged and mapped to 500 in the HTTP pipeline.

