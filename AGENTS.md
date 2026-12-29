# Carcass

Open-source, modular infrastructure framework for modern .NET applications.

## Overview

- Purpose: Provides reusable infrastructure building blocks for .NET applications, including data access, multitenancy, metadata, serialization, HTTP, real-time messaging, and API documentation. Consumers install only the packages they need.
- Owner: Serhii Kokhan ([@kokhans](https://github.com/kokhans))
- Stack: C# on .NET 11 (`net11.0`), xUnit, Shouldly, NSubstitute, Entity Framework Core 11, MongoDB.Driver, ASP.NET Core, native OpenAPI (`Microsoft.AspNetCore.OpenApi`), and System.Text.Json.

## Project Structure

```text
src/
  Carcass.Core/               Core abstractions, accessors, Result<T>, JSON serialization, helpers, and extensions.
  Carcass.Http/               ASP.NET Core HTTP pipeline, identity, ProblemDetails, correlation, CORS, and telemetry helpers.
  Carcass.Logging/            ILogger adapters with redaction and safe scope enrichment.
  Carcass.Metadata/           Tenant-aware metadata store and ad-hoc metadata accessors.
  Carcass.OpenApi/            Native .NET 11 OpenAPI options, schema conventions, transformers, and UI index.
  Carcass.SignalR/            Typed SignalR hubs, publishers, envelopes, tenant targeting, outbox dispatch, and metrics.
  Data/                       Data.Core contracts plus Entity Framework Core and MongoDB providers with tenant isolation, event sourcing, and outbox support.
  Multitenancy/               Framework-agnostic tenant core plus ASP.NET Core resolution middleware, strategies, and stores.
tests/
  Carcass.Core.UnitTests/     xUnit tests for Carcass.Core.
  Carcass.Modules.UnitTests/  xUnit tests for every other module.
scripts/                      PowerShell script for packing.
docs/                         Getting-started, package, and release process guides.
```

## Commands

- `dotnet restore Carcass.slnx --locked-mode && dotnet format style Carcass.slnx --verify-no-changes --no-restore && dotnet build Carcass.slnx -c Release --no-restore && dotnet test Carcass.slnx -c Release --no-build`: Runs the full verification used by CI.
- `dotnet build Carcass.slnx -c Release --no-restore`: Builds the solution with analyzers and warnings treated as errors.
- `dotnet test Carcass.slnx -c Release --no-build`: Runs the test suite.
- `dotnet format style Carcass.slnx --verify-no-changes --no-restore`: Checks code style against `.editorconfig`.
- `pwsh ./scripts/NuGetPackAndPublish.ps1 -Version '<version>'`: Packs all `src` projects and pushes them to `local-feed` by default.

## Conventions

- Package versions live in `Directory.Packages.props`; project files reference packages without a version. Reason: central package management.
- `packages.lock.json` files are committed. After a dependency change, run `dotnet restore Carcass.slnx` and commit the updated lock files. Reason: CI restores with `--locked-mode`.
- Public members have XML documentation comments. Reason: `GenerateDocumentationFile` and `TreatWarningsAsErrors` turn missing documentation into build errors.
- Dependency-injection extension methods live in the `Microsoft.Extensions.DependencyInjection` namespace. Reason: consumers register modules with a single `using`.
- Carcass uses native .NET dependency injection only. Reason: no Autofac packages or per-tenant container emulation are part of v3.
- Every `src/**/*.csproj` project owns a sibling `README.md` that is packed as its NuGet readme. Reason: each package documents its own API and configuration.
- Every C# and PowerShell file starts with the MIT license header with the copyright years `2022-2026`. Reason: license compliance across all files.
- Tests follow `Given..._When..._Then...` naming and use Shouldly assertions. Reason: consistent, readable test names.
- `CHANGELOG.md` and release notes are generated from git history by `git-cliff` using `cliff.toml`. Reason: changelog and release notes stay consistent with commits.

## Security

- Secrets come from environment variables such as `NUGET_API_KEY` in `scripts/NuGetPackAndPublish.ps1`. Never print, log, or commit them.
- Never log tokens, passwords, personal data, or full request bodies.
- Never disable authentication, authorization, input validation, or TLS to make a task pass.
- Use the least privilege needed for service accounts, tokens, and CI credentials.
- Never concatenate untrusted input into queries, shell commands, or markup.
- Local, dev, and test environments use fake data and fake credentials, never production values.
- Report suspected vulnerabilities privately to [security@serhiikokhan.com](mailto:security@serhiikokhan.com), not in a public issue.

## Version Control

- The agent works on a branch that follows a short kebab-case name (e.g., `dotnet11-migration`) and never commits directly to the default branch (`main`).
- Commits follow a plain imperative sentence that starts with a classifying verb (e.g., `Add ...`, `Fix ...`, `Remove ...`, `Update ...`), and contain one logical change.
- PRs follow `pull_request_template.md` and state what changed and how it was verified.
- The agent never runs `git push`. A developer reviews the agent's commits on the branch and pushes by hand.
- **Never:** edit generated files; force-push or rewrite shared history.
- Never amend, rebase, or squash commits that already exist on a shared branch.

## Testing

- Framework: xUnit with Shouldly assertions and NSubstitute substitutes.
- Tests live in `tests/Carcass.Core.UnitTests` and `tests/Carcass.Modules.UnitTests`, mirroring the `src/` folder layout.
- New behavior and bug fixes start with a failing test.
- Tests are deterministic and offline, with external services faked at the boundary; Entity Framework Core tests use SQLite in-memory connections.
- Cover the failure path as well as the happy path.
- **Never** skip, delete, or weaken tests to make them pass.

## Boundaries

- **Always:** run the verify command before committing; update docs and tests with the change.
- **Ask first:** adding or upgrading dependencies; adding a new package or project to `Carcass.slnx`; schema or migration changes; public API changes; authentication or authorization changes; CI/CD or infrastructure config; deleting files or data.
- **Do not edit:** `SECURITY.md`, `pull_request_template.md`, `LICENSE`, `CODE_OF_CONDUCT.md`, `CONTRIBUTING.md`, or files under `.github/ISSUE_TEMPLATE/` unless the user explicitly asks.
- **Never:** disable, skip, or bypass a check to get a green result.

## Writing Style

- One H1 per file. Headings and subheadings use Title Case.
- Never use em dashes or double dashes in prose. Use a colon, comma, or period.
- Write American English and spell words as Merriam-Webster does: "standardization", "handwritten".
- Put a comma before the last "and" or "or" in a list of three or more items: "print, log, and commit".
- Put a comma after "e.g." and "i.e.".
- Capitalize product names as their owners do: Git, GitHub, macOS, Node.js.
- Bold, not backticks, marks a label at the start of a bullet, with the colon inside the bold: "**Always:**".
- Never use contractions. Write "do not", "does not", "cannot", "is not", "it is", and "you are", not "don't", "doesn't", "can't", "isn't", "it's", and "you're". Possessives such as "the agent's commits" stay.
- Headings use "and", never "&".
- One rule per bullet, in plain present tense: "Server code validates every request." Add the reason only when it is not obvious.
- No introductions, summaries, filler, or motivational text.
- Put packages, files, APIs, commands, flags, and environment variables in backticks.
- Every fenced code block declares a language.
- Links to repository files are relative.
- Comments explain why, not what.
- Keep descriptions short and plain: one sentence in present tense that says what it is or does, not how it works. Do not start with "This function".
- Name Markdown files in lowercase-kebab-case (e.g., `getting-started.md`), except well-known root files that tools look for by name, which stay UPPERCASE with underscores between words (e.g., `README.md`, `CHANGELOG.md`, `AGENTS.md`, `TODO.md`, `CODE_OF_CONDUCT.md`).
- Do not apply these rules to `SECURITY.md`, `pull_request_template.md`, `LICENSE`, `CODE_OF_CONDUCT.md`, `CONTRIBUTING.md`, or files under `.github/ISSUE_TEMPLATE/`.

## Gotchas

- `TreatWarningsAsErrors` is enabled, so analyzer warnings and missing XML documentation fail the build.
- `dotnet restore --locked-mode` fails after a dependency change until `packages.lock.json` files are regenerated with a normal restore.
- Never edit `packages.lock.json` files by hand; they are generated by `dotnet restore`.
- `.editorconfig` enforces CRLF line endings and UTF-8 BOM, so the style check fails on C# files saved with LF or without a BOM.
- `tests/Carcass.Core.UnitTests` disables XML documentation generation, while all `src` projects require it.
- `src/Directory.Build.props` packs each project's own `README.md`, `icon.png`, and `icon.svg` into its package and fails the build or pack when a sibling `README.md` is missing.
- Entity Framework Core tests use SQLite in-memory connections; the Entity Framework Core InMemory provider is not referenced.

## References

- Getting started: [docs/getting-started.md](docs/getting-started.md)
- Package map and dependency injection quickstarts: [docs/packages.md](docs/packages.md)
- Feature overview and repository commands: [README.md](README.md)
- Contribution guidelines: [CONTRIBUTING.md](CONTRIBUTING.md)
- Releasing: [docs/releasing.md](docs/releasing.md)
- Security policy: [SECURITY.md](SECURITY.md)

## Agent Instructions

1. **Think before writing.** State assumptions. If a request has several readings, list them and ask instead of picking silently.
2. **Simplicity first.** Write the minimum that solves the task. No speculative features, abstractions, or configurability.
3. **Surgical changes.** Touch only what the task needs and match existing style. Mention unrelated problems; do not fix them unasked.
4. **Goal-driven.** Turn the task into checkable criteria (usually tests). For multi-step work, give a short plan with a check per step.
5. **Report honestly.** Say what you ran, what passed, and what you could not verify.
