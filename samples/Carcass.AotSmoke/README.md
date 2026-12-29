# Carcass AOT Smoke

Minimal Native AOT and trimming smoke sample for Carcass event registration, source-generated serialization, dependency injection, and a minimal API endpoint.

## Publish and Run

```bash
dotnet publish samples/Carcass.AotSmoke/Carcass.AotSmoke.csproj -c Release -r osx-arm64 --self-contained true -o /tmp/carcass-aot
/tmp/carcass-aot/Carcass.AotSmoke
```

The sample registers `SmokeEvent` with explicit `JsonSerializerContext` serializer delegates, registers Carcass HTTP and event-sourcing services, maps `/smoke`, starts the host on a loopback port, and verifies the endpoint response. A successful run prints `Carcass AOT smoke passed.`.

The reflection-based serialization provider methods are intentionally avoided by the smoke path. The trimmed build uses the explicit delegate overloads of `DomainEventTypeRegistry.Register` and `AddCarcassDomainEvent`.

