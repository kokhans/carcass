# OpenAPI

`Carcass.OpenApi` provides native .NET 11 OpenAPI 3.2 document generation with XML documentation, security metadata, multi-document support, schema conventions, transformer hooks, failure response schemas, and a lightweight document index UI.

## Registration

```csharp
using Carcass.OpenApi.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassOpenApi(options =>
{
    options.Title = "Orders API";
    options.Version = "1.0";
    options.Documents =
    [
        new CarcassOpenApiDocumentOptions
        {
            Name = "v1",
            Title = "Orders API",
            Version = "1.0"
        },
        new CarcassOpenApiDocumentOptions
        {
            Name = "v2",
            Title = "Orders API",
            Version = "2.0"
        }
    ];
});

WebApplication app = builder.Build();
app.UseCarcassOpenApi();
app.UseCarcassOpenApiUi();
```

Document JSON endpoints are mapped at `/openapi/{documentName}.json` by default. The UI index is mapped at `/openapi/ui`.

`AddCarcassOpenApi(configuration)` binds the `Carcass:OpenApi` configuration section. Options are validated when registered and invalid routes or duplicate document names throw `InvalidOperationException`.

## Configuration

| Option                     | Default            | Purpose                                                   |
| -------------------------- | ------------------ | --------------------------------------------------------- |
| `DocumentName`             | `v1`               | Default single document name                              |
| `Title`                    | `Carcass API`      | Default document title                                    |
| `Version`                  | `v1`               | Default document version                                  |
| `Description`              | `null`             | Optional default description                              |
| `RoutePrefix`              | `/openapi`         | JSON document route prefix                                |
| `IncludeXmlDocumentation`  | `true`             | Loads XML documentation files                             |
| `XmlDocumentationFiles`    | Empty              | Explicit XML files; empty scans the application directory |
| `IncludeBearerSecurity`    | `true`             | Adds the bearer security scheme                           |
| `BearerSchemeName`         | `Bearer`           | Security scheme name                                      |
| `IncludeTenantHeader`      | `true`             | Adds the tenant header parameter                          |
| `TenantHeaderName`         | `X-Tenant-Id`      | Tenant header name                                        |
| `IncludeCorrelationHeader` | `true`             | Adds the correlation header parameter                     |
| `CorrelationHeaderName`    | `X-Correlation-Id` | Correlation header name                                   |
| `IncludeFailureResponses`  | `true`             | Adds validation and domain failure responses              |
| `Documents`                | Empty              | Versioned document definitions                            |
| `Ui`                       | `/openapi/ui`      | Lightweight UI options                                    |

Each document option supports `Name`, `Title`, `Version`, `Description`, and `IncludeInUi`.

## Document Conventions

- Documents default to OpenAPI 3.2.
- XML documentation supplies operation summaries, remarks, parameter descriptions, and response descriptions.
- `[Obsolete]` operations and schemas are marked deprecated.
- `CarcassDocumentTransformer` applies document info and security metadata.
- `CarcassOperationTransformer` adds tenant and correlation headers, XML documentation, deprecation flags, binary and server-sent event media types, and failure responses.
- `CarcassSchemaTransformer` describes `Result<T>`, `ProblemDetails`, paged results, enums, strongly typed identifiers, unions, and binary payloads.
- `OpenApiSchemaConventions` creates deterministic schema reference identifiers such as `ResultOfOrder`, `PagedResultOfOrder`, and `OrderIdArray`.

## XML Documentation

Enable XML documentation in the application project:

```xml
<PropertyGroup>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
</PropertyGroup>
```

Write XML documentation on endpoints and response models:

```csharp
/// <summary>
///     Creates a new order.
/// </summary>
/// <param name="request">The order details.</param>
/// <returns>The created order identifier.</returns>
app.MapPost("/orders", CreateOrderAsync)
    .WithName("CreateOrder")
    .Produces<PlaceOrderResponse>(StatusCodes.Status201Created)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
```

When `XmlDocumentationFiles` is empty, the catalog scans XML files in the application base directory. Explicit paths are useful when documentation files are stored outside the output directory.

## Failure Response Schemas

When `IncludeFailureResponses` is true, affected operations receive `application/problem+json` responses for 400, 409, and 422. The document includes reusable component schemas:

- `ValidationProblemDetails` with `errors`, `traceId`, and `correlationId`.
- `DomainProblemDetails` with `code`, optional `errors`, `traceId`, and `correlationId`.

The schemas and examples match the HTTP mapping in `Carcass.Http`:

```json
{
    "type": "https://httpstatuses.io/400",
    "title": "Bad Request",
    "status": 400,
    "detail": "Order amount must be greater than zero.",
    "code": "orders.invalid-amount",
    "errors": {
        "Amount": ["Order amount must be greater than zero."]
    },
    "traceId": "00-...",
    "correlationId": "..."
}
```

Use the failure response contract consistently:

- Return validation failures through `ValidateAsync`.
- Throw `DomainException` for business rule, missing resource, conflict, and forbidden failures.
- Add response metadata with `Produces` and `ProducesProblem` on endpoints that document explicit contracts.
- Set `IncludeFailureResponses = false` only when a custom pipeline owns all failure response documentation.

## Custom Transformers

Transformer hooks run after the built-in transformations.

```csharp
using Microsoft.OpenApi;

services.AddCarcassOpenApi(options =>
{
    options.DocumentTransformers.Add((document, context, cancellationToken) =>
    {
        document.Info.Description = "Orders API for tenant-aware order processing.";
        return Task.CompletedTask;
    });

    options.OperationTransformers.Add((operation, context, cancellationToken) =>
    {
        operation.Summary ??= "Custom operation summary";
        return Task.CompletedTask;
    });

    options.SchemaTransformers.Add((schema, context, cancellationToken) =>
    {
        schema.Description ??= "Described by a custom schema convention.";
        return Task.CompletedTask;
    });
});
```

Use custom transformers for API-specific metadata. Avoid moving business documentation into generic transformer code that hides endpoint contracts.

## UI Index

`UseCarcassOpenApiUi()` maps an HTML index with links to every document marked with `IncludeInUi = true`. Disable the index with `options.Ui.Enabled = false`.

The built-in UI is an index, not an interactive API explorer. Applications that need an interactive explorer can expose another documentation UI that reads the generated OpenAPI documents while keeping the Carcass document pipeline.

## AOT and Trimming

`Carcass.OpenApi` relies on ASP.NET Core OpenAPI metadata and XML documentation scanning. It is a development and documentation integration; the Native AOT smoke sample covers event registration, serialization, dependency injection, and minimal API endpoints rather than OpenAPI document generation.

For trimmed applications that must generate documents at runtime, verify XML documentation files and the OpenAPI transformer pipeline in the target deployment.

## Troubleshooting

- **Document is empty or missing operation metadata:** Verify endpoint response metadata with `Produces` and `ProducesProblem`, and ensure XML documentation files are copied to the output.
- **Failure response schemas do not appear:** Check that `IncludeFailureResponses` is true and that the operation has route metadata; the transformer adds failure responses to documented operations.
- **Duplicate document route:** Check `Documents` for duplicate names and verify `RoutePrefix` is unique in the application.
- **Schema names vary:** Use `OpenApiSchemaConventions` identifiers or attach explicit schema metadata to the response type.

