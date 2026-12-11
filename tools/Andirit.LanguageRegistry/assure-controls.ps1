<#
.SYNOPSIS
Assurance-level negative and positive controls for the language capability
registry governance mechanism.

.DESCRIPTION
Qualifies the *assurance orchestration* (the same entrypoint CI invokes) rather
than the validator's internal checks: each deliberately defective repository
state must make the entrypoint exit non-zero. Controls run against an isolated
temporary copy; the canonical repository is never mutated.

Local emulation of the CI job. Hosted execution is a separate evidence item
(see the commission's hosted-CI qualification).
#>
[CmdletBinding()]
param(
    [string]$RepositoryRoot,
    [switch]$FullControls
)

$ErrorActionPreference = 'Stop'
$scriptDirectory = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($scriptDirectory)) {
    $scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
}
if ([string]::IsNullOrWhiteSpace($RepositoryRoot)) {
    $RepositoryRoot = Split-Path -Parent (Split-Path -Parent $scriptDirectory)
}

$assure = Join-Path $scriptDirectory 'assure.ps1'
$workRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("andirit-assurance-controls-" + [System.Guid]::NewGuid().ToString('N').Substring(0, 8))

function Copy-AssuranceTree {
    $destination = Join-Path $workRoot 'tree'
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    foreach ($relative in @(
        'docs/languages',
        'docs/language-feature-matrix.md',
        'docs/language-support-roadmap.md',
        'tools/Andirit.LanguageRegistry',
        '.gitignore'
    )) {
        $source = Join-Path $RepositoryRoot $relative
        if (-not (Test-Path $source)) { continue }
        $target = Join-Path $destination $relative
        if (Test-Path $source -PathType Container) {
            Copy-Item -Path $source -Destination $target -Recurse -Force
        }
        else {
            $parent = Split-Path -Parent $target
            New-Item -ItemType Directory -Force -Path $parent | Out-Null
            Copy-Item -Path $source -Destination $target -Force
        }
    }

    # The tool's build output and the repository root files the validator links.
    Copy-Item -Path (Join-Path $RepositoryRoot 'README.md') -Destination (Join-Path $destination 'README.md') -Force
    Copy-Item -Path (Join-Path $RepositoryRoot 'CHANGELOG.md') -Destination (Join-Path $destination 'CHANGELOG.md') -Force
    Copy-Item -Path (Join-Path $RepositoryRoot 'docs/verse-structural-profile.md') -Destination (Join-Path $destination 'docs/verse-structural-profile.md') -Force
    $evidenceRoot = Join-Path $RepositoryRoot 'docs/evidence'
    foreach ($name in 'ANDIRIT-LANGUAGE-INTELLIGENCE-01', 'ANDIRIT-LANGUAGE-REGISTRY-01') {
        $source = Join-Path $evidenceRoot $name
        if (Test-Path $source) {
            Copy-Item -Path $source -Destination (Join-Path (Join-Path $destination 'docs/evidence') $name) -Recurse -Force
        }
    }
    return $destination
}

$tree = Copy-AssuranceTree
$results = New-Object System.Collections.Generic.List[object]

function Test-AssuranceControl {
    param([string]$Id, [string]$Name, [scriptblock]$Mutation, [string]$Document)
    $relative = $Document.Replace('/', [System.IO.Path]::DirectorySeparatorChar)
    $full = Join-Path $tree $relative
    $pristine = [System.IO.File]::ReadAllText($full)
    $code = -1
    try {
        try {
            [System.IO.File]::WriteAllText($full, (& $Mutation $pristine))
            $previousPreference = $ErrorActionPreference
            $ErrorActionPreference = 'SilentlyContinue'
            try {
                $output = & powershell -NoProfile -ExecutionPolicy Bypass -File $assure -RepositoryRoot $tree -SkipControls 2>&1
            }
            finally {
                $ErrorActionPreference = $previousPreference
            }
            $code = $LASTEXITCODE
        }
        catch {
            $code = 1
            $output = $_.Exception.Message
        }

        $firstError = ($output | Where-Object { "$_" -match '^error:' } | Select-Object -First 1)
        if (-not $firstError) { $firstError = ($output | Select-Object -Last 1) }
        $passed = $code -ne 0
        $results.Add([pscustomobject]@{ Id = $Id; Name = $Name; Expected = 'non-zero exit'; Exit = $code; Result = if ($passed) { 'PASS' } else { 'FAIL' }; Detail = "$firstError" })
    }
    finally {
        [System.IO.File]::WriteAllText($full, $pristine)
    }
}

try {
    # Controls that must be rejected by the full assurance entrypoint.
    Test-AssuranceControl 'NC-LA01' 'Invalid registry structure' { param($t) ($t).Substring(0, [Math]::Max(10, $t.Length - 40)) } 'docs/languages/capability-registry.json'
    Test-AssuranceControl 'NC-LA02' 'Duplicate capability identifier' {
        param($t) $t -replace '"id": "declaration.module"', '"id": "declaration.namespace"', 1 } 'docs/languages/capability-registry.json'
    Test-AssuranceControl 'NC-LA03' 'Broken evidence reference' {
        param($t) $t -replace 'docs/tests/Andirit.CSharp.Tests/CSharpCodeGraphPluginTests.cs', 'docs/tests/does-not-exist.cs', 1 } 'docs/languages/capability-registry.json'
    Test-AssuranceControl 'NC-LA04' 'Unsupported maturity upgrade' {
        param($t) $t -replace '"support": "P"', '"support": "S"', 1 } 'docs/languages/capability-registry.json'
    Test-AssuranceControl 'NC-LA06' 'Unpublished capability presented as published' {
        param($t) $t -replace '"release": "0.2.0-preview.9"', '"release": "9.9.9-preview.9"', 1 } 'docs/languages/capability-registry.json'
    Test-AssuranceControl 'NC-LA08' 'Missing language matrix row' {
        param($t) ($t -split "`n" | Where-Object { $_ -notmatch '^\| Declaration discovery \|' }) -join "`n" } 'README.md'
    Test-AssuranceControl 'NC-LA09' 'Stale generated README region' {
        param($t) $t -replace '\| Source discovery \| S ', '| Source discovery | X ', 1 } 'README.md'
    Test-AssuranceControl 'NC-LA10' 'Stale generated language profile' {
        param($t) $t -replace 'Source discovery \(`source-discovery`\)', 'Source discovery (edited)', 1 } 'docs/languages/csharp.md'
    Test-AssuranceControl 'NC-LA11' 'Missing generated-section marker' {
        param($t) $t -replace '<!--\s*registry:begin feature-matrix\s*-->', '', 1 } 'docs/languages/csharp.md'
    Test-AssuranceControl 'NC-LA13' 'Missing release section or misleading release representation' {
        param($t) $t -replace '"release": "0.2.0-preview.9"', '"release": "0.2.0-preview.98"', 1 } 'docs/languages/capability-registry.json'
    Test-AssuranceControl 'NC-LA14' 'Obsolete identifier reuse without migration' {
        param($t) $t -replace '"typescript.interface-binding"', '"typescript.obsolete-binding"', 1 } 'docs/languages/capability-registry.json'
    Test-AssuranceControl 'NC-LA16' 'Relevant evidence change not excluded' {
        param($t) $t -replace 'docs/tests/Andirit.TreeSitter.Tests/TreeSitterElixirPluginTests.cs', 'docs/tests/renamed-elixir-tests.cs', 1 } 'docs/languages/capability-registry.json'

    if ($FullControls) {
        Test-AssuranceControl 'NC-LA05' 'Planned capability represented as implemented' {
            param($t) $t -replace '"support": "N"', '"support": "P"', 1 } 'docs/languages/capability-registry.json'
        Test-AssuranceControl 'NC-LA07' 'Contradictory qualification claim' {
            param($t) $t -replace '"qualification": "fixture-verified"', '"qualification": "not-assessed"', 1 } 'docs/languages/capability-registry.json'
        Test-AssuranceControl 'NC-LA12' 'Unauthorized out-of-region modification during generation' {
            param($t) ($t -replace '\*\*Common capabilities\*\*', '**Common capabilities (hand-edited)**', 1) } 'docs/languages/csharp.md'

        # NC-LA15 is a structural check, not a defect injection: the assurance
        # orchestration must not contain constructs that could mask a validator
        # failure, and must accumulate failures rather than trust the last
        # command's exit code. A success-path `exit 0` is not masking.
        $workflow = Join-Path $RepositoryRoot '.github/workflows/registry-assurance.yml'
        $entrypoint = Join-Path $RepositoryRoot 'tools/Andirit.LanguageRegistry/assure.ps1'
        $masking = @()
        foreach ($file in $workflow, $entrypoint) {
            foreach ($line in [System.IO.File]::ReadAllLines($file)) {
                if ($line -match 'continue-on-error' -or $line -match '\|\s*Out-Null' -or $line -match '2>\$null') {
                    $masking += "$([System.IO.Path]::GetFileName($file)): $($line.Trim())"
                }
            }
        }
        $entrypointText = [System.IO.File]::ReadAllText($entrypoint)
        $accumulates = $entrypointText.Contains('$script:failures++')
        $propagates = $entrypointText.Contains('exit 1')
        $passed = ($masking.Count -eq 0) -and $accumulates -and $propagates
        $results.Add([pscustomobject]@{
            Id = 'NC-LA15'; Name = 'Validator failure not masked by orchestration'; Expected = 'no masking constructs; failures accumulated and propagated';
            Exit = if ($passed) { 0 } else { 1 };
            Result = if ($passed) { 'PASS' } else { 'FAIL' };
            Detail = if ($passed) { "no masking constructs; accumulates=$accumulates; propagates=$propagates" } else { "$($masking -join '; '); accumulates=$accumulates; propagates=$propagates" }
        })
    }
}
finally {
    try {
        Get-ChildItem -Path $workRoot -Recurse -File -Force | ForEach-Object { $_.IsReadOnly = $false }
        [System.IO.Directory]::Delete($workRoot, $true)
    }
    catch {
        Write-Host "note: temp root cleanup deferred ($($_.Exception.Message)): $workRoot"
    }
}

Write-Host ''
Write-Host 'assurance control summary'
Write-Host '-----------------------'
foreach ($r in $results) {
    Write-Host ("{0}  {1,-9} {2,-52} exit={3}" -f $r.Result, $r.Id, $r.Name, $r.Exit)
}
$failed = @($results | Where-Object { $_.Result -eq 'FAIL' }).Count
Write-Host ''
Write-Host "assurance controls: $($results.Count - $failed)/$($results.Count) rejected as required"
if ($failed -gt 0) { exit 1 }
exit 0