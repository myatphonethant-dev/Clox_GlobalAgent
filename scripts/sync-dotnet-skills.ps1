<#
.SYNOPSIS
    Pulls and syncs selected plugins from Microsoft's dotnet/skills repository into Clox.

.EXAMPLE
    .\scripts\sync-dotnet-skills.ps1
    .\scripts\sync-dotnet-skills.ps1 -Plugins @("dotnet", "dotnet-aspnetcore", "dotnet-data") -Clean
#>

[CmdletBinding()]
param(
    [string]$RepoUrl = "https://github.com/dotnet/skills.git",
    [string]$Branch = "main",
    [string[]]$Plugins = @(
        "dotnet",
        "dotnet-aspnetcore",
        "dotnet-data",
        "dotnet-diag",
        "dotnet-test"
    ),
    [string]$TargetDir = "",
    [switch]$Clean
)

$ErrorActionPreference = "Stop"

# Resolve paths relative to the Clox repository root
$RepoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($TargetDir)) {
    $TargetDir = Join-Path $RepoRoot "data\skills\dotnet"
}
$CacheDir = Join-Path $env:TEMP "clox-dotnet-skills-cache"

Write-Host "==> Syncing dotnet/skills into: $TargetDir" -ForegroundColor Cyan

# 1. Clone or pull the upstream repository in a temp cache
if (-not (Test-Path (Join-Path $CacheDir ".git"))) {
    Write-Host "Cloning $RepoUrl (branch: $Branch)..." -ForegroundColor Yellow
    if (Test-Path $CacheDir) {
        Remove-Item -Recurse -Force $CacheDir
    }
    git clone --depth 1 --branch $Branch $RepoUrl $CacheDir | Out-Null
}
else {
    Write-Host "Updating cached repository..." -ForegroundColor Yellow
    git -C $CacheDir fetch --depth 1 origin $Branch | Out-Null
    git -C $CacheDir reset --hard "origin/$Branch" | Out-Null
}

# 2. Load marketplace.json if available to validate plugin names & resolve paths
$ManifestPath = Join-Path $CacheDir ".github\plugin\marketplace.json"
$PluginMap = @{}

if (Test-Path $ManifestPath) {
    $Manifest = Get-Content $ManifestPath -Raw | ConvertFrom-Json
    foreach ($entry in $Manifest.plugins) {
        $relativeSource = ($entry.source -replace '^\./', '') -replace '/', '\'
        $PluginMap[$entry.name] = Join-Path $CacheDir $relativeSource
    }
}

# 3. Ensure target directory exists (and optionally purge stale skills)
if ($Clean -and (Test-Path $TargetDir)) {
    Write-Host "Cleaning existing skills in $TargetDir..." -ForegroundColor Yellow
    Get-ChildItem -Path $TargetDir -Exclude ".gitkeep" | Remove-Item -Recurse -Force
}
if (-not (Test-Path $TargetDir)) {
    New-Item -ItemType Directory -Path $TargetDir -Force | Out-Null
}

# 4. Copy each selected plugin's skills into data/skills/dotnet/
$SyncedCount = 0

foreach ($pluginName in $Plugins) {
    $pluginRoot = if ($PluginMap.ContainsKey($pluginName)) {
        $PluginMap[$pluginName]
    }
    else {
        Join-Path $CacheDir "plugins\$pluginName"
    }

    $skillsSourceDir = Join-Path $pluginRoot "skills"
    if (-not (Test-Path $skillsSourceDir)) {
        Write-Warning "Plugin '$pluginName' not found at '$skillsSourceDir'. Skipping."
        continue
    }

    $skillFolders = Get-ChildItem -Path $skillsSourceDir -Directory
    foreach ($skillFolder in $skillFolders) {
        $skillFile = Join-Path $skillFolder.FullName "SKILL.md"
        if (-not (Test-Path $skillFile)) {
            continue
        }

        $destSkillDir = Join-Path $TargetDir $skillFolder.Name
        if (Test-Path $destSkillDir) {
            Remove-Item -Recurse -Force $destSkillDir
        }

        Copy-Item -Path $skillFolder.FullName -Destination $destSkillDir -Recurse -Force
        $SyncedCount++
        Write-Host "  [+] $($pluginName)/$($skillFolder.Name)" -ForegroundColor Green
    }
}

# 5. Write a local sync manifest so you know which plugins/commit are installed
$CommitHash = (git -C $CacheDir rev-parse --short HEAD).Trim()
$SyncMetadata = [ordered]@{
    source     = $RepoUrl
    branch     = $Branch
    commit     = $CommitHash
    syncedAt   = (Get-Date).ToUniversalTime().ToString("o")
    plugins    = $Plugins
    skillCount = $SyncedCount
}
$SyncMetadataPath = Join-Path $TargetDir ".sync-manifest.json"
$SyncMetadata | ConvertTo-Json -Depth 4 | Set-Content -Path $SyncMetadataPath -Encoding UTF8

Write-Host "`nDone! Synced $SyncedCount skills (commit $CommitHash) into $TargetDir." -ForegroundColor Cyan