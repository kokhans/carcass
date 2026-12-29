# Carcass.OpenApi

`Carcass.OpenApi` adds native .NET 11 OpenAPI 3.2 document generation, XML documentation, security metadata, multi-document support, schema conventions, transformer hooks, failure response schemas, and a lightweight document index UI.

## Install

```bash
dotnet add package Carcass.OpenApi
```

## Registration

```csharp
using Carcass.OpenApi.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassOpenApi(options =>
{
    options.Title = "Orders API";
    options.Version = "1.0";
    options.Description = "Tenant-aware order management API.";
    options.Documents =
    [
        new CarcassOpenApiDocumentOptions {Name = "v1", Title = "Orders API", Version = "1.0"},
        new CarcassOpenApiDocumentOptions {Name = "v2", Title = "Orders API", Version = "2.0"}
    ];
});

WebApplication app = builder.Build();
app.UseCarcassOpenApi();
app.UseCarcassOpenApiUi();
```

Endpoints:

- `/openapi/{documentName}.json` by default.
- `/openapi/ui` for the lightweight document index.

`AddCarcassOpenApi(configuration)` binds the `Carcass:OpenApi` section. Options are validated when registered. Duplicate document names and invalid route prefixes throw `InvalidOperationException`.

## Options

| Option                     | Default            | Purpose                                          |
| -------------------------- | ------------------ | ------------------------------------------------ |
| `DocumentName`             | `v1`               | Default document name                            |
| `Title`                    | `Carcass API`      | Default title                                    |
| `Version`                  | `v1`               | Default version                                  |
| `Description`              | `null`             | Optional description                             |
| `RoutePrefix`              | `/openapi`         | Document route prefix                            |
| `IncludeXmlDocumentation`  | `true`             | Loads XML documentation                          |
| `XmlDocumentationFiles`    | Empty              | Explicit XML files; empty scans output directory |
| `IncludeBearerSecurity`    | `true`             | Adds bearer security scheme                      |
| `BearerSchemeName`         | `Bearer`           | Scheme name                                      |
| `IncludeTenantHeader`      | `true`             | Adds tenant header parameter                     |
| `TenantHeaderName`         | `X-Tenant-Id`      | Header name                                      |
| `IncludeCorrelationHeader` | `true`             | Adds correlation header parameter                |
| `CorrelationHeaderName`    | `X-Correlation-Id` | Header name                                      |
| `IncludeFailureResponses`  | `true`             | Adds validation and domain failure responses     |
| `Documents`                | Empty              | Versioned document definitions                   |
| `Ui`                       | `/openapi/ui`      | Lightweight UI options                           |

Each document supports `Name`, `Title`, `Version`, `Description`, and `IncludeInUi`.

## Transformers

Built-in transformer order:

1. Document transformer applies info and security metadata.
2. Operation transformer adds tenant and correlation headers, XML documentation, deprecation flags, binary or server-sent event media types, and failure responses.
3. Schema transformer describes `Result<T>`, `ProblemDetails`, paged results, enums, strongly typed identifiers, unions, and binary payloads.
4. Custom hooks run after built-in transformations.

```csharp
services.AddCarcassOpenApi(options =>
{
    options.DocumentTransformers.Add((document, context, cancellationToken) =>
    {
        document.Info.Description = "Custom API description.";
        return Task.CompletedTask;
    });

    options.OperationTransformers.Add((operation, context, cancellationToken) =>
    {
        operation.Summary ??= "Custom summary.";
        return Task.CompletedTask;
    });

    options.SchemaTransformers.Add((schema, context, cancellationToken) =>
    {
        schema.Description ??= "Custom schema description.";
        return Task.CompletedTask;
    });
});
```

## Schema Conventions

`OpenApiSchemaConventions` creates deterministic reference identifiers such as:

- `ResultOfOrder`
- `PagedResultOfOrder`
- `OrderIdArray`
- `ProblemDetails`
- `ValidationProblemDetails`
- `DomainProblemDetails`

Conventions cover:

- `Result<T>` and non-generic `Result`.
- `ProblemDetails` and problem extensions.
- Paged result wrappers.
- Strongly typed identifiers.
- Enums.
- Unions.
- Binary payloads.
- Server-sent events.

## Failure Responses

When `IncludeFailureResponses` is true, operations receive `application/problem+json` responses for 400, 409, and 422 with schemas and examples matching `Carcass.Http`:

- `ValidationProblemDetails`: `errors`, `traceId`, `correlationId`.
- `DomainProblemDetails`: `code`, optional `errors`, `traceId`, `correlationId`.

Document endpoints with response metadata:

```csharp
app.MapPost("/orders", CreateOrderAsync)
    .WithName("CreateOrder")
    .Produces<PlaceOrderResponse>(StatusCodes.Status201Created)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
```

Set `IncludeFailureResponses = false` only when a custom pipeline owns failure documentation.

## XML Documentation

Set `GenerateDocumentationFile` in the application project. Place XML comments on handlers, endpoints, parameters, and response models. Leave `XmlDocumentationFiles` empty to scan the application output directory, or list explicit files.

The catalog maps member identifiers to operation summaries, remarks, parameter descriptions, and response descriptions.

## UI Index

`UseCarcassOpenApiUi` maps an HTML page listing configured documents marked with `IncludeInUi = true`. Disable it with `options.Ui.Enabled = false`.

The UI is an index, not an interactive explorer. It uses encoded document names and routes; do not place user-controlled values in document names or route prefixes.

## Failure Modes and Limits

- Applying `[Obsolete]` marks operations and schemas deprecated.
- Missing XML files leave operation descriptions empty; documents still generate.
- Operations without response metadata may have incomplete response schemas.
- Duplicate document names fail validation.
- XML documentation scanning reads files from the output directory; trimmed deployments must verify file availability.
- OpenAPI document generation is not covered by the AOT smoke path; validate trimming behavior when enabling it in trimmed applications.

## Review Checklist

- Every endpoint has a stable operation name and explicit response metadata.
- Failure statuses match the exception and validation mapping.
- Schema reference identifiers are deterministic across documents.
- Custom transformer hooks do not hide endpoint metadata.
- XML documentation builds without warnings.
- The UI index only lists intended documents.
- Document routes are protected or disabled when the API is not public.

