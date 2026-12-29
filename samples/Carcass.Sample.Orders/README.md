# Carcass Orders Sample

Runnable minimal API sample for orders built with Carcass domain primitives, event sourcing, explicit handlers, validation, transactional outbox processing, and SQLite.

## Run

```bash
dotnet run --project samples/Carcass.Sample.Orders --urls http://127.0.0.1:5080
```

The application creates `orders-sample.db` in the current working directory and starts a background outbox worker.

## Exercise

```bash
curl -X POST http://127.0.0.1:5080/orders \
  -H 'Content-Type: application/json' \
  -d '{"amount":42.50,"currency":"USD","customerName":"Ada Lovelace"}'

curl -X GET http://127.0.0.1:5080/orders/<order-id>

curl -X POST http://127.0.0.1:5080/orders/<order-id>/complete

curl -X POST http://127.0.0.1:5080/outbox/process
```

Invalid requests return a validation `application/problem+json` response. Missing orders and invalid order state changes return stable `ProblemDetails` responses through `UseCarcassHttp`.

## Tests

```bash
dotnet test tests/Carcass.Sample.Orders.UnitTests
```

The tests use xUnit, Shouldly, Given/When/Then names, and in-memory SQLite with no external services.

