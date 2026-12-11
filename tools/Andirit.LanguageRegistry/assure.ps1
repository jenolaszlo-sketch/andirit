<#
.SYNOPSIS
Local entrypoint for Andirit language capability registry assurance.

.DESCRIPTION
Runs the same three assurance modes the CI workflow enforces, plus the tool's
formatting gate, against the current repository. Read-only: it never modifies
the working tree and never regenerates documentation.

Exit codes: 0 = all assurance modes clean; 1 = a mode reported violations.
#>
[CmdletBinding()]
param(
    [string]$RepositoryRoot,
    [switch]$SkipControls
)

$scriptDirectory = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($scriptDirectory)) {
    $scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
}
if ([string]::IsNullOrWhiteSpace($RepositoryRoot)) {
    # <repo>/tools/Andirit.LanguageRegistry/assure.ps1 -> <repo>
    $RepositoryRoot = Split-Path -Parent (Split-Path -Parent $scriptDirectory)
}

$ErrorActionPreference = 'Stop'
$project = Join-Path $scriptDirectory 'Andirit.LanguageRegistry.csproj'
$failures = 0

function Invoke-AssuranceStep {
    param([string]$Title, [string[]]$Arguments)
    Write-Host ""
    Write-Host "=== $Title ===" -ForegroundColor Cyan
    & dotnet run --project $project --no-build -- @Arguments
    $code = $LASTEXITCODE
    if ($code -ne 0) {
        Write-Host "FAILED ($code): $Title" -ForegroundColor Red
        Write-Host "Remediation: inspect the diagnostics above, edit docs/languages/capability-registry.json (or the affected document), then re-run this script. See docs/languages/registry/validator-contract.md." -ForegroundColor Yellow
        $script:failures++
    }
    return $code
}

Push-Location $RepositoryRoot
try {
    Invoke-AssuranceStep 'Registry and documentation validation' @('validate', '--root', $RepositoryRoot)
    Invoke-AssuranceStep 'Generated documentation drift' @('generate', '--root', $RepositoryRoot, '--check')
    if (-not $SkipControls) {
        Invoke-AssuranceStep 'Validator control fixtures' @('controls', '--root', $RepositoryRoot)
    }

    Write-Host ""
    if ($failures -eq 0) {
        Write-Host 'registry assurance: CLEAN' -ForegroundColor Green
        exit 0
    }

    Write-Host "registry assurance: $failures mode(s) failed" -ForegroundColor Red
    exit 1
}
finally {
    Pop-Location
}