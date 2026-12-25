# TODO

Manual follow-up steps for the Carcass v3 release.

## Vulnerability Follow-Up

- [ ] Run `dotnet restore Carcass.slnx --locked-mode` and `dotnet list Carcass.slnx package --vulnerable --include-transitive`; confirm there are no `NU1903` warnings or known vulnerable packages.
- [ ] Deprecate `Carcass.Yaml.Core` and `Carcass.Yaml.YamlDotNet` on nuget.org with the message: "Retired because YAML support was removed due to GHSA-r5w3-c3gf-w53h in YamlDotNet 18.1.1. Use Carcass.Core and System.Text.Json."
- [ ] Deprecate `Carcass.Json.Core` and `Carcass.Json.SystemTextJson` on nuget.org, pointing to `Carcass.Core` and the `Carcass.Core.Json` namespaces.
- [ ] Unlist old vulnerable or retired package versions on nuget.org. Published packages cannot be hard deleted, so deprecation and unlisting are the only options.
- [ ] Rotate `NUGET_API_KEY` if it was exposed or is older than 90 days, then update the repository secret.
- [ ] Check GitHub Dependabot alerts, secret scanning, and code scanning after the branch is pushed; enable the features if they are disabled.
- [ ] Confirm `SECURITY.md` documents the supported versions and the private reporting address after the refactoring.

## Release Follow-Up

- [ ] Review the generated release notes for breaking changes: removed `Carcass.Swashbuckle`, removed YAML and JSON packages, `IJsonProvider` moved to `ISerializationProvider`, JSON types moved to `Carcass.Core.Json`, and multitenancy split into core and ASP.NET Core packages.
- [ ] Deprecate `Carcass.Swashbuckle` on nuget.org with a pointer to `Carcass.OpenApi`.
- [ ] Check GitHub Actions secrets and permissions: `NUGET_API_KEY` must exist, and the release workflow needs `contents: write` to create GitHub Releases.
- [ ] Decide whether `.github/workflows/changelog.yml` may commit directly to `main` or must open a pull request; adjust branch protection if direct commits are blocked.
- [ ] Run `pwsh ./scripts/NuGetPackAndPublish.ps1 -Version '<version>'` locally and inspect the `.nupkg` metadata: README, `icon.png`, license, repository URL, and release notes.
- [ ] Verify the package list on nuget.org after publishing and confirm the new packages point to `Carcass.Core`.
- [ ] Update downstream consumers, templates, and samples that reference `Carcass.Swashbuckle`, `Carcass.Yaml.*`, `Carcass.Json.*`, or `IJsonProvider`.
