# Security

Carcass provides primitives for secure infrastructure composition. Applications remain responsible for authentication, authorization policy, secrets management, dependency updates, and deployment hardening.

## Authentication and Authorization

Carcass does not bundle an authentication provider. Register ASP.NET Core authentication and authorization, then use Carcass helpers:

- `HttpUserIdentityProvider` resolves the current user identifier from a configured claim.
- `HttpUserIdAccessor` exposes the identifier through `IUserIdAccessor`.
- `ClaimsPrincipalExtensions.HasClaim` checks claim presence.
- `ClaimsPrincipalExtensions.HasPermission` supports exact permissions, `*`, and prefix wildcards.
- `ClaimsPrincipalExtensions.GetPermissions` combines permission claims with `scope` and `scp` values for the default permission type.
- `CarcassHub` is annotated with `[Authorize]`; application hubs can add stricter authorization attributes.

Do not treat claim helpers as an authorization policy engine. Enforce endpoint authorization with `RequireAuthorization`, policies, and resource checks.

## Input Validation

- Validate every HTTP request model with `ValidateAsync` before invoking a handler.
- Keep DataAnnotations on request models and validate domain invariants in domain methods.
- Do not concatenate untrusted input into SQL, MongoDB filters, shell commands, markup, or URLs.
- Use parameterized queries and provider APIs.
- Reject invalid tenant identifiers, correlation identifiers, and message metadata.
- Keep request body size limits and JSON depth limits appropriate for the API.

## Tenant Isolation

- Resolve tenants only from trusted request metadata or authenticated claims.
- Reject conflicting tenant sources when more than one strategy is active.
- Validate that the tenant exists and is active.
- Do not accept a tenant identifier from a command body when it can be derived from context.
- Do not share a tenant-scoped `DbContext` or MongoDB session across tenant requests.
- Use a separate administrative context and identity path for cross-tenant work.
- Include tenant filters and indexes in query and schema reviews.

## Secrets and Configuration

- Store connection strings, API keys, and signing material in environment variables or a secret manager.
- Never commit secrets, tokens, passwords, or production credentials.
- Use fake credentials and fake data in local, development, and test environments.
- Never print secrets in logs, tool output, errors, or generated documentation.
- Rotate `NUGET_API_KEY` and other CI credentials on a regular schedule and after suspected exposure.
- Follow least privilege for database users, service accounts, and CI tokens.

## Logging and Error Responses

- `Carcass.Logging` redacts known sensitive property names, bearer tokens, and `key=value` credential patterns.
- Redaction is a defense-in-depth aid; do not log secrets intentionally.
- `LoggingScopeEnricher` adds only `traceId`, `correlationId`, `tenantId`, and `userId`.
- Keep `CarcassHttpOptions.IncludeExceptionDetails` false in production.
- Return stable ProblemDetails codes and messages. Do not expose stack traces or internal prompts.
- `SignalR` maps unhandled errors to safe `HubException` messages unless details are explicitly enabled.

## HTTP Hardening

`Carcass.Http` provides:

- Correlation identifier validation with length and control-character checks.
- Security headers: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, optional `Content-Security-Policy`, `Permissions-Policy`, and HSTS.
- Configurable forwarded header processing.
- Built-in rate limiting for single-instance protection.
- CORS policy validation requiring at least one allowed origin.
- Response compression and output cache registration.
- Health endpoint mapping.

Configure TLS termination and HSTS carefully in reverse proxy deployments. Use forwarded headers only from trusted proxies.

## Outbox, Inbox, and Event Data

- Treat outbox and inbox payloads as untrusted at consumer boundaries.
- Validate message schemas and version fields before dispatching business logic.
- Keep idempotency keys stable and scoped to the producer and operation.
- Do not persist secrets in event payloads, outbox messages, or audit values.
- Keep audit redaction enabled and extend sensitive property names for application-specific fields.
- Limit event and outbox payload sizes to avoid resource exhaustion.
- Protect dead-letter or retry paths from unbounded growth.

## Dependency and Supply Chain Security

- Centralize package versions in `Directory.Packages.props`.
- Commit `packages.lock.json` files and restore with `--locked-mode` in CI.
- Run `dotnet list Carcass.slnx package --vulnerable --include-transitive` before releases.
- Keep provider packages isolated so optional dependencies do not enter core packages.
- Review dependency changes for license, vulnerability, and maintenance risk.
- Enable GitHub Dependabot alerts, secret scanning, and code scanning.
- Report suspected vulnerabilities privately to security@serhiikokhan.com, not in a public issue.

## Repository Commands

```bash
dotnet restore Carcass.slnx --locked-mode
dotnet list Carcass.slnx package --vulnerable --include-transitive
dotnet test Carcass.slnx -c Release --no-build
```

