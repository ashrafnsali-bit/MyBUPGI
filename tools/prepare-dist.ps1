<#
.SYNOPSIS
  Assembles a publish-ready folder for MyBUPGI and validates the WebGL payload.

.DESCRIPTION
  The game is served from the repository root on GitHub Pages:
    /              -> Arabic landing page (index.html)
    /docs/         -> playable WebGL build
    /web/          -> shared css / js / images
  Unity rewrites docs/index.html on every build, so this script always restores
  the hand-written game shell from web/game-page.html before publishing.

.PARAMETER Output
  Destination folder. Defaults to <repo>/dist.

.PARAMETER SkipCopy
  Only run the validation report (no files are written).

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools/prepare-dist.ps1
  powershell -ExecutionPolicy Bypass -File tools/prepare-dist.ps1 -Output C:\temp\mybupgi-dist
#>
[CmdletBinding()]
param(
    [string]$Output,
    [switch]$SkipCopy
)

$ErrorActionPreference = "Stop"
if (-not $Output) { $Output = Join-Path $PSScriptRoot "..\dist" }
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$web = Join-Path $root "web"
$docs = Join-Path $root "docs"
$build = Join-Path $docs "Build"

function Write-Step($message) {
    Write-Host ""
    Write-Host "== $message" -ForegroundColor Cyan
}

function Format-Size([long]$bytes) {
    if ($bytes -ge 1MB) { return ("{0:N2} MB" -f ($bytes / 1MB)) }
    if ($bytes -ge 1KB) { return ("{0:N1} KB" -f ($bytes / 1KB)) }
    return "$bytes B"
}

Write-Step "Checking project layout"
$required = @(
    "index.html",
    "privacy.html",
    "sw.js",
    "manifest.webmanifest",
    "robots.txt",
    "sitemap.xml",
    "_headers",
    "netlify.toml",
    "web\site.css",
    "web\game-page.html",
    "web\og-cover.png",
    "web\icon-192.png",
    "web\icon-512.png",
    "docs\multiplayer.js"
)
$missing = @()
foreach ($rel in $required) {
    if (-not (Test-Path (Join-Path $root $rel))) { $missing += $rel }
}
if ($missing.Count -gt 0) {
    Write-Host "Missing files:" -ForegroundColor Red
    $missing | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    exit 1
}
Write-Host "Layout OK ($($required.Count) files)" -ForegroundColor Green

Write-Step "Inspecting WebGL build payload"
if (-not (Test-Path $build)) {
    Write-Host "docs/Build not found - run the Unity WebGL build first." -ForegroundColor Red
    exit 1
}

$patternNames = @("docs.data.unityweb", "docs.wasm.unityweb", "docs.framework.js.unityweb", "docs.loader.js")
$total = 0
foreach ($name in $patternNames) {
    $file = Join-Path $build $name
    if (-not (Test-Path $file)) {
        Write-Host "  MISSING $name" -ForegroundColor Red
        continue
    }
    $len = (Get-Item $file).Length
    $total += $len
    $hint = ""
    if ($len -gt 2) {
        $bytes = [System.IO.File]::ReadAllBytes($file)
        if ($bytes[0] -eq 0x1F -and $bytes[1] -eq 0x8B) { $hint = "gzip" }
        elseif ($name -like "*.unityweb" -and ($bytes[0] -eq 0x5D -or $bytes[0] -eq 0x5B -or $bytes[0] -eq 0x0C -or $bytes[0] -eq 0x8B)) { $hint = "brotli or raw" }
    }
    Write-Host ("  {0,-30} {1,12}  {2}" -f $name, (Format-Size $len), $hint)
}
Write-Host ("  {0,-30} {1,12}" -f "TOTAL", (Format-Size $total)) -ForegroundColor Yellow

if ($total -gt 45MB) {
    Write-Host "WARNING: payload is large for a browser game; consider stripping unused assets or lowering texture quality." -ForegroundColor Yellow
}

if ($SkipCopy) {
    Write-Step "Validation only (-SkipCopy) - done"
    exit 0
}

Write-Step "Assembling publish folder: $Output"
if (Test-Path $Output) { Remove-Item $Output -Recurse -Force }
New-Item -ItemType Directory -Path $Output | Out-Null

# Root pages + metadata
Copy-Item (Join-Path $root "index.html") $Output
Copy-Item (Join-Path $root "privacy.html") $Output
Copy-Item (Join-Path $root "sw.js") $Output
Copy-Item (Join-Path $root "manifest.webmanifest") $Output
Copy-Item (Join-Path $root "robots.txt") $Output
Copy-Item (Join-Path $root "sitemap.xml") $Output
if (Test-Path (Join-Path $root "_headers")) { Copy-Item (Join-Path $root "_headers") $Output }
if (Test-Path (Join-Path $root "netlify.toml")) { Copy-Item (Join-Path $root "netlify.toml") $Output }
Copy-Item (Join-Path $root ".nojekyll") $Output -ErrorAction SilentlyContinue

# Shared web assets (without the page source itself)
$webOut = Join-Path $Output "web"
New-Item -ItemType Directory -Path $webOut | Out-Null
Get-ChildItem $web -File | Where-Object { $_.Name -ne "game-page.html" } | Copy-Item -Destination $webOut

# Playable build, with the custom shell restored
$docsOut = Join-Path $Output "docs"
New-Item -ItemType Directory -Path $docsOut | Out-Null
Get-ChildItem $docs -Force | Copy-Item -Destination $docsOut -Recurse
Copy-Item (Join-Path $web "game-page.html") (Join-Path $docsOut "index.html") -Force
Copy-Item (Join-Path $web "analytics.js") (Join-Path $docsOut "analytics.js") -Force
Copy-Item (Join-Path $web "analytics-config.js") (Join-Path $docsOut "analytics-config.js") -Force

# Never ship editor/log leftovers
foreach ($junk in @("hs_err_pid*.log", "replay_pid*.log")) {
    Get-ChildItem $Output -Filter $junk -Recurse -ErrorAction SilentlyContinue | Remove-Item -Force
}

Write-Step "Result"
$count = (Get-ChildItem $Output -Recurse -File | Measure-Object).Count
$bytes = (Get-ChildItem $Output -Recurse -File | Measure-Object -Property Length -Sum).Sum
Write-Host ("  Files: {0}  Total: {1}" -f $count, (Format-Size $bytes)) -ForegroundColor Green
Write-Host "  Publish this folder, or deploy the repository root directly." -ForegroundColor Gray
