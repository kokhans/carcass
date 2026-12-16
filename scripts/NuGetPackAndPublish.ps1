# MIT License
#
# Copyright (c) 2022-2026 Serhii Kokhan
#
# Permission is hereby granted, free of charge, to any person obtaining a copy
# of this software and associated documentation files (the "Software"), to deal
# in the Software without restriction, including without limitation the rights
# to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
# copies of the Software, and to permit persons to whom the Software is
# furnished to do so, subject to the following conditions:
#
# The above copyright notice and this permission notice shall be included in all
# copies or substantial portions of the Software.
#
# THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
# IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
# FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
# AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
# LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
# OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
# SOFTWARE.

param (
    [Parameter(Mandatory = $true)]
    [Alias("V")]
    [string]$Version,

    [string]$Source = "",

    [string]$ApiKey = "",

    [switch]$SkipRestore
)

$ErrorActionPreference = "Stop"

$RootPath = (Resolve-Path -Path (Join-Path $PSScriptRoot "..")).Path
$SrcPath = Join-Path -Path $RootPath -ChildPath "src"
$OutputDir = Join-Path -Path $RootPath -ChildPath "nupkgs"
$SolutionPath = Join-Path -Path $RootPath -ChildPath "Carcass.slnx"

function Write-Log {
    param (
        [string]$Message,
        [string]$Level = "INFO"
    )

    Write-Host ("[{0}]: {1}" -f $Level.ToUpperInvariant(), $Message)
}

function Validate-Version {
    param (
        [string]$Value
    )

    if (-not $Value -or $Value -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?(\+[0-9A-Za-z.-]+)?$') {
        throw "Invalid version format. Provide a valid semantic version (for example, '1.0.0' or '1.0.0-beta1')."
    }
}

Validate-Version -Value $Version

if (-not (Test-Path -Path $OutputDir)) {
    New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
}

if (-not $SkipRestore) {
    Write-Log "Restoring solution: $SolutionPath"
    dotnet restore $SolutionPath --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet restore failed with exit code $LASTEXITCODE."
    }
}

$Projects = Get-ChildItem -Path $SrcPath -Recurse -Filter "*.csproj" | Sort-Object FullName
if (-not $Projects) {
    throw "No projects were found under '$SrcPath'."
}

foreach ($Project in $Projects) {
    Write-Log "Packing project: $($Project.BaseName)"
    dotnet pack $Project.FullName `
        --configuration Release `
        --no-restore `
        --output $OutputDir `
        --nologo `
        -p:PackageVersion=$Version
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet pack failed for '$($Project.FullName)' with exit code $LASTEXITCODE."
    }
}

$Packages = Get-ChildItem -Path $OutputDir -Filter "*.$Version.nupkg" | Sort-Object Name
if (-not $Packages) {
    throw "No packages matching version '$Version' were produced in '$OutputDir'."
}

if (-not $Source) {
    $Source = Join-Path -Path $RootPath -ChildPath "local-feed"
}

if ($Source -notmatch '^https?://') {
    if (-not (Test-Path -Path $Source)) {
        New-Item -ItemType Directory -Force -Path $Source | Out-Null
    }
}

foreach ($Package in $Packages) {
    Write-Log "Publishing $($Package.Name) to $Source"
    $PushArguments = @(
        "nuget",
        "push",
        $Package.FullName,
        "--source",
        $Source,
        "--skip-duplicate",
        "--nologo"
    )
    if ($ApiKey) {
        $PushArguments += @("--api-key", $ApiKey)
    }

    & dotnet @PushArguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet nuget push failed for '$($Package.FullName)' with exit code $LASTEXITCODE."
    }
}

Write-Log "Completed packing and publishing $($Packages.Count) package(s) for version $Version."
