#===============================================================================
# ANDIRIT-MCP-OPERATIONAL-HOTFIX-RELEASE-01 — Operational transition procedure
#
# Upgrades the owner's OpenCode Andirit MCP server installation to the verified
# public release Andirit.Mcp.Server 0.2.0-preview.12, and provides a rollback
# path to 0.2.0-preview.10.
#
# PURPOSE:  Restore real Andirit MCP operation after the Policy Store
#           operational failure (NullReferenceException in repository router)
#           fixed in 0.2.0-preview.11 / 0.2.0-preview.12.
#
# USAGE:    Review the script, then run it from an elevated PowerShell prompt
#           AFTER closing OpenCode (the script does NOT close OpenCode itself,
#           per the commission constraint).
#
# IDEMPOTENT: Safe to re-run; makes no unnecessary configuration changes.
#           Dry-run (no -PerformUpgrade/-Rollback) performs no mutations: no
#           processes are terminated and no packages are installed.
#===============================================================================
[CmdletBinding()]
param(
    # The OpenCode MCP configuration file to inspect/update.
    [string]$OpenCodeConfig = "$env:USERPROFILE\.config\opencode\opencode.json",

    # Directory holding persistent graph databases (preserved across upgrade).
    [string]$StorageRoot = "<policy-store-root>",

    # Whether to perform the NuGet upgrade (set $true to actually upgrade).
    [switch]$PerformUpgrade,

    # Whether to roll back to 0.2.0-preview.10 instead of upgrading.
    [switch]$Rollback
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
$scriptDir = Split-Path -Parent $PSCommandPath
$transitionRecord = Join-Path $scriptDir "andirit-mcp-transition-$(Get-Date -Format 'yyyyMMdd-HHmmss').log"

function Write-Record([string]$message) {
    $ts = Get-Date -Format 'yyyy-MM-ddTHH:mm:ss zzz'
    "$ts`t$message" | Tee-Object -FilePath $transitionRecord -Append
}

Write-Record "========== ANDIRIT MCP operational transition started =========="
Write-Record "OpenCode config: $OpenCodeConfig"
Write-Record "Storage root:    $StorageRoot"
Write-Record "PerformUpgrade:  $PerformUpgrade"
Write-Record "Rollback:        $Rollback"

#-------------------------------------------------------------------------------
# 1. Detect OpenCode and Andirit MCP processes
#-------------------------------------------------------------------------------
Write-Record "--- Phase 1: detect processes ---"
$andiritProcesses = Get-Process -Name "dotnet" -ErrorAction SilentlyContinue |
    Where-Object { $_.Modules.FileName -like "*Andirit.Mcp.Server*" } |
    Select-Object Id, ProcessName, @{N="File";E={$_.Modules.FileName -join ","}}, StartTime

$openCodeProcesses = Get-Process | Where-Object { $_.ProcessName -like "*opencode*" } |
    Select-Object Id, ProcessName, StartTime

Write-Record "Andirit MCP (dotnet hosting Andirit.Mcp.Server) processes:"
if ($andiritProcesses) { $andiritProcesses | ForEach-Object { Write-Record "  PID $($_.Id): $($_.File)" } }
else { Write-Record "  none detected" }
Write-Record "OpenCode processes:"
if ($openCodeProcesses) { $openCodeProcesses | ForEach-Object { Write-Record "  PID $($_.Id) $($_.ProcessName) started $($_.StartTime)" } }
else { Write-Record "  none detected" }

#-------------------------------------------------------------------------------
# 2. Terminate Andirit MCP server processes (not OpenCode, not unrelated .NET)
#    Skipped in dry-run mode so that -PerformUpgrade/-Rollback is required to
#    make any change to running processes.
#-------------------------------------------------------------------------------
Write-Record "--- Phase 2: terminate Andirit MCP server processes ---"
$isMutating = $PerformUpgrade -or $Rollback
if (-not $isMutating) {
    Write-Record "  dry-run: skipping process termination (no mutation performed)"
} elseif ($andiritProcesses) {
    foreach ($p in $andiritProcesses) {
        Write-Record "  terminating PID $($p.Id) ($($p.File))"
        try {
            Stop-Process -Id $p.Id -Force -ErrorAction Stop
            Write-Record "  PID $($p.Id) terminated"
        } catch {
            Write-Record "  WARNING: could not terminate PID $($p.Id): $_"
        }
    }
    # Wait for release of installation/database file locks
    Start-Sleep -Seconds 3
} else {
    Write-Record "  no Andirit MCP server processes to terminate"
}

#-------------------------------------------------------------------------------
# 3. Verify no process retains the server installation or database files
#-------------------------------------------------------------------------------
Write-Record "--- Phase 3: verify file locks released ---"
$dll = "$env:USERPROFILE\.dotnet\tools\Andirit.Mcp.Server.dll"
$locked = $false
$pathsToCheck = @($dll)
if ($StorageRoot -and $StorageRoot -ne "<policy-store-root>") {
    $pathsToCheck += "$StorageRoot\appsettings.json"
} else {
    Write-Record "  storage root not set to a real path; skipping storage lock check"
}
foreach ($path in $pathsToCheck) {
    if (Test-Path $path) {
        $holders = Get-Process -ErrorAction SilentlyContinue |
            Where-Object { $_.Modules.FileName -like "*$path*" } |
            Select-Object -ExpandProperty Id
        if ($holders) {
            Write-Record "  LOCKED: $path held by PID $($holders -join ',')"
            $locked = $true
        } else {
            Write-Record "  free:   $path"
        }
    } else {
        Write-Record "  absent: $path (may be installed elsewhere)"
    }
}
if ($locked) {
    Write-Record "  WARNING: some files remain locked; stop OpenCode and retry."
}

#-------------------------------------------------------------------------------
# 4. Identify existing installation method and OpenCode MCP configuration
#-------------------------------------------------------------------------------
Write-Record "--- Phase 4: identify installation and config ---"
$installedVersion = $null
$installMethod = "unknown"
$toolList = dotnet tool list -g 2>$null | Select-String "andirit.mcp.server"
if ($toolList) {
    $installMethod = "global tool (dotnet tool)"
    $installedVersion = ($toolList.ToString() -split "\s+")[1]
    Write-Record "  installed via $installMethod, version $installedVersion"
} else {
    Write-Record "  andirit.mcp.server not found as a global tool"
}

if (Test-Path $OpenCodeConfig) {
    Write-Record "  OpenCode config present: $OpenCodeConfig"
    # Inspect the andirit MCP server entry (command, environment, protocol)
    try {
        $config = Get-Content $OpenCodeConfig -Raw | ConvertFrom-Json
        if ($config.mcp.servers.andirit) {
            $srv = $config.mcp.servers.andirit
            Write-Record "  OpenCode MCP 'andirit' server configured"
            Write-Record "    command: $($srv.command) $($srv.args -join ' ')"
            if ($srv.env) { Write-Record "    env:     $($srv.env | ConvertTo-Json -Compress)" }
        } else {
            Write-Record "  OpenCode MCP 'andirit' server NOT configured"
        }
    } catch {
        Write-Record "  WARNING: could not parse OpenCode config: $_"
    }
} else {
    Write-Record "  OpenCode config not found at $OpenCodeConfig"
}

#-------------------------------------------------------------------------------
# 5. Upgrade / rollback the server package
#-------------------------------------------------------------------------------
Write-Record "--- Phase 5: package transition ---"
$targetVersion = if ($Rollback) { "0.2.0-preview.10" } else { "0.2.0-preview.12" }

if (-not ($PerformUpgrade -or $Rollback)) {
    Write-Record "  DRY RUN: neither -PerformUpgrade nor -Rollback specified; no change made."
    Write-Record "  To apply, re-run with -PerformUpgrade (to $targetVersion) or -Rollback."
}
else {
    Write-Record "  Transitioning to Andirit.Mcp.Server $targetVersion"
    # Uninstall current, then install target from nuget.org (public release).
    # The installed command is 'andirit-mcp'.
    try {
        dotnet tool uninstall -g andirit.mcp.server 2>$null | Out-Null
        Write-Record "  uninstalled existing andirit.mcp.server"
    } catch {
        Write-Record "  uninstall returned (may already be absent): $_"
    }
    $installArgs = @("tool", "install", "-g", "andirit.mcp.server",
                     "--version", $targetVersion, "--source", "https://api.nuget.org/v3/index.json")
    Write-Record "  installing: dotnet $($installArgs -join ' ')"
    dotnet @installArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Record "  ERROR: installation failed (exit $LASTEXITCODE)"
        exit $LASTEXITCODE
    }
    Write-Record "  installed Andirit.Mcp.Server $targetVersion"
}

#-------------------------------------------------------------------------------
# 6. Verify executable and package version identity
#-------------------------------------------------------------------------------
Write-Record "--- Phase 6: verify version identity ---"
$exe = Get-Command "andirit-mcp" -ErrorAction SilentlyContinue
if ($exe) {
    $exePath = $exe.Source
    Write-Record "  andirit-mcp resolved to: $exePath"
} else {
    Write-Record "  WARNING: andirit-mcp not on PATH; ensure ~/.dotnet/tools is on PATH"
    $exePath = "$env:USERPROFILE\.dotnet\tools\andirit-mcp.exe"
}

$postVersion = $null
$toolList2 = dotnet tool list -g 2>$null | Select-String "andirit.mcp.server"
if ($toolList2) {
    $postVersion = ($toolList2.ToString() -split "\s+")[1]
    Write-Record "  global tool version: $postVersion"
}
if ($postVersion -ne $targetVersion) {
    Write-Record "  ERROR: expected $targetVersion, found $postVersion"
    exit 1
}
Write-Record "  version identity verified: $postVersion == $targetVersion"

#-------------------------------------------------------------------------------
# 7. Preserve existing configuration and persistent storage under D:
#-------------------------------------------------------------------------------
Write-Record "--- Phase 7: confirm configuration and storage preserved ---"
if (Test-Path $OpenCodeConfig) {
    Write-Record "  OpenCode config unchanged: $OpenCodeConfig (no config edits made by this script)"
}
if ($StorageRoot -and $StorageRoot -ne "<policy-store-root>") {
    if (Test-Path $StorageRoot) {
        Write-Record "  storage root preserved:  $StorageRoot (no graph databases deleted or rebuilt)"
    } else {
        Write-Record "  storage root not found:  $StorageRoot (persistent storage may be elsewhere)"
    }
} else {
    Write-Record "  storage root not set to a real path; skipping storage preservation check"
}

#-------------------------------------------------------------------------------
# 8. Rollback note
#-------------------------------------------------------------------------------
Write-Record "--- Rollback procedure ---"
Write-Record "  To roll back to 0.2.0-preview.10, re-run this script with -Rollback."
Write-Record "  This uninstalls the current release and reinstalls 0.2.0-preview.10."
Write-Record "  Persistent graph databases are unaffected by either direction."

#-------------------------------------------------------------------------------
# 9. Post-upgrade: restart OpenCode and run MCP preflight
#-------------------------------------------------------------------------------
Write-Record "--- Post-upgrade instructions (operator) ---"
Write-Record "  1. Close OpenCode completely (the script does not close it for you)."
Write-Record "  2. Restart OpenCode so it loads the upgraded andirit-mcp server."
Write-Record "  3. Run the MCP preflight against <policy-store-root>:"
Write-Record "     - MCP initialize succeeds"
Write-Record "     - tools/list returns the seven Andirit tools"
Write-Record "     - status resolves the repository (Path alias honored)"
Write-Record "     - explore/search return meaningful results"
Write-Record "     - invalid input returns actionable classified errors"
Write-Record "     - server remains available after a rejected request"
Write-Record "  4. Confirm stderr diagnostics carry correlation IDs (protocol stdout clean)."

Write-Record "========== ANDIRIT MCP operational transition complete =========="
Write-Record "Record written to: $transitionRecord"
