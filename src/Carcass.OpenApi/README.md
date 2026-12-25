# Carcass.OpenApi

OpenAPI 3.2 document generation for ASP.NET Core built on `Microsoft.AspNetCore.OpenApi`, with document conventions, XML documentation, security metadata, multi-document support, transformer hooks, and a lightweight document index UI.

## Installation

```bash
dotnet add package Carcass.OpenApi
```

## Quickstart

```csharp
using Carcass.OpenApi.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassOpenApi(options =>
{
    options.Title = "Orders API";
    options.Version = "v1";
    options.Description = "Order management endpoints.";
    options.Documents =
    [
        new CarcassOpenApiDocumentOptions {Name = "v1", Title = "Orders API", Version = "1.0"},
        new CarcassOpenApiDocumentOptions {Name = "v2", Title = "Orders API", Version = "2.0"}
    ];
});

WebApplication app = builder.Build();
app.MapControllers();
app.UseCarcassOpenApi();
app.UseCarcassOpenApiUi();
```

The document endpoints are mapped at `/openapi/{documentName}.json` by default, and the lightweight UI index is mapped at `/openapi/ui`.

## Dependency Injection

```csharp
using Carcass.OpenApi.Options;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassOpenApi(configuration);
services.AddCarcassOpenApi(options =>
{
    options.IncludeBearerSecurity = true;
    options.BearerSchemeName = "Bearer";
    options.IncludeTenantHeader = true;
    options.TenantHeaderName = "X-Tenant-Id";
    options.IncludeCorrelationHeader = true;
    options.CorrelationHeaderName = "X-Correlation-Id";
    options.DocumentTransformers.Add((document, context, cancellationToken) => Task.CompletedTask);
    options.OperationTransformers.Add((operation, context, cancellationToken) => Task.CompletedTask);
    options.SchemaTransformers.Add((schema, context, cancellationToken) => Task.CompletedTask);
});
```

`AddCarcassOpenApi(configuration)` binds the `Carcass:OpenApi` section. `AddCarcassOpenApi(Action<CarcassOpenApiOptions>)` configures options in code. Options are validated when registered, and invalid options throw `InvalidOperationException`.

## Configuration

| Option                     | Default            | Purpose                                                                    |
| -------------------------- | ------------------ | -------------------------------------------------------------------------- |
| `DocumentName`             | `v1`               | Default single document name.                                              |
| `Title`                    | `Carcass API`      | Default document title.                                                    |
| `Version`                  | `v1`               | Default document version.                                                  |
| `Description`              | `null`             | Optional default document description.                                     |
| `RoutePrefix`              | `/openapi`         | Route prefix for JSON document endpoints.                                  |
| `IncludeXmlDocumentation`  | `true`             | Loads XML documentation files.                                             |
| `XmlDocumentationFiles`    | Empty              | Explicit XML documentation files; empty scans the application directory.   |
| `IncludeBearerSecurity`    | `true`             | Adds the bearer security scheme and requirement.                           |
| `BearerSchemeName`         | `Bearer`           | Security scheme name.                                                      |
| `IncludeTenantHeader`      | `true`             | Adds the tenant header parameter to operations.                            |
| `TenantHeaderName`         | `X-Tenant-Id`      | Tenant header name.                                                        |
| `IncludeCorrelationHeader` | `true`             | Adds the correlation header parameter to operations.                       |
| `CorrelationHeaderName`    | `X-Correlation-Id` | Correlation header name.                                                   |
| `IncludeFailureResponses`  | `true`             | Adds validation and domain failure response schemas and examples.          |
| `Documents`                | Empty              | Versioned documents; empty generates one document from the default values. |
| `Ui`                       | `/openapi/ui`      | Lightweight UI options.                                                    |

Each document option supports `Name`, `Title`, `Version`, `Description`, and `IncludeInUi`. Duplicate document names and invalid routes fail validation.

## Document Conventions

- Documents default to OpenAPI 3.2.
- XML documentation supplies operation summaries, remarks, parameter descriptions, and response descriptions when XML documentation files are available.
- `[Obsolete]` methods and schemas are marked deprecated.
- `CarcassDocumentTransformer` sets document info and security metadata.
- `CarcassOperationTransformer` adds tenant and correlation header parameters, XML documentation, deprecation flags, binary or server-sent event media types, and 400, 409, and 422 `application/problem+json` failure responses for affected operations when `IncludeFailureResponses` is enabled.
- `ProblemDetailsSchemaFactory` adds reusable `ValidationProblemDetails` and `DomainProblemDetails` component schemas with examples that match the HTTP problem mapping, including the `code`, `errors`, `traceId`, and `correlationId` extensions.
- `CarcassSchemaTransformer` describes `Result<T>`, `ProblemDetails`, paged results, enums, strongly typed identifiers, unions, and binary payloads.
- `OpenApiSchemaConventions` creates deterministic schema reference IDs such as `ResultOfOrder`, `PagedResultOfOrder`, and `OrderIdArray`.
- Custom document, operation, and schema transformer hooks run after the built-in transformations.

## XML Documentation

Set `GenerateDocumentationFile` in the application project and leave `IncludeXmlDocumentation` enabled. The package scans XML files in the application base directory or reads the files listed in `XmlDocumentationFiles`.

## UI

`UseCarcassOpenApiUi` maps a lightweight HTML index that links to configured document JSON endpoints. The UI adapter is separate from document generation and can be disabled with `options.Ui.Enabled = false`.

## Limitations

- The built-in UI is a document index and does not bundle an interactive API explorer.
- Schema conventions rely on ASP.NET Core OpenAPI metadata. Controllers and minimal API endpoints must expose response metadata for response schemas.
- XML documentation is only available when the application produces XML documentation files.
- OpenAPI endpoints are provided by ASP.NET Core OpenAPI; Carcass adds conventions, transformers, XML documentation, failure response schemas, and the document index UI.
- The `IncludeFailureResponses` option controls whether generated failure responses are added to operations.
