# TODO

## Deferred Work

- [ ] Evaluate multi-version support for `net10.0` LTS and `net11.0`: package version strategy, validation compatibility, OpenAPI differences, test matrix, and CI impact.

## Release Follow-Up

- [ ] Deprecate `Carcass.Swashbuckle` on nuget.org with a pointer to `Carcass.OpenApi`.
- [ ] Deprecate `Carcass.Yaml.Core` and `Carcass.Yaml.YamlDotNet` on nuget.org with the message: "Retired because YAML support was removed due to GHSA-r5w3-c3gf-w53h in YamlDotNet 18.1.1. Use Carcass.Core and System.Text.Json."
- [ ] Deprecate `Carcass.Json.Core` and `Carcass.Json.SystemTextJson` on nuget.org, pointing to `Carcass.Core` and the `Carcass.Core.Json` namespaces.
- [ ] Unlist old vulnerable or retired package versions on nuget.org. Published packages cannot be hard deleted, so deprecation and unlisting are the only options.
- [ ] Rotate `NUGET_API_KEY` if it was exposed or is older than 90 days, then update the repository secret.
- [ ] Check GitHub Dependabot alerts, secret scanning, and code scanning after the branch is pushed; enable the features if they are disabled.
- [ ] Check GitHub Actions secrets and permissions: `NUGET_API_KEY` must exist, and the release workflow needs `contents: write` to create GitHub Releases.
- [ ] Decide whether `.github/workflows/changelog.yml` may commit directly to `main` or must open a pull request; adjust branch protection if direct commits are blocked.
- [ ] Review the generated release notes and `CHANGELOG.md` for breaking changes and formatting before the next tag.
- [ ] Run `pwsh ./scripts/NuGetPackAndPublish.ps1 -Version '<version>'` locally and inspect the `.nupkg` metadata: README, `icon.png`, license, repository URL, and release notes.
- [ ] Verify the published package list on nuget.org and confirm each package points to `Carcass.Core` and the intended repository.
