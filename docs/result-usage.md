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

