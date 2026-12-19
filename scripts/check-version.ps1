<#
.SYNOPSIS
  Checks that a release tag is the version in the code: HintDot.Version, which every batch sends as
  unity/<version>, and the package's package.json. Run it before tagging: this repository has no CI.

.PARAMETER Tag
  The tag about to be made, such as v0.1.0-rc.8.

.EXAMPLE
  scripts/check-version.ps1 -Tag v0.1.0-rc.8
#>
param(
    [Parameter(Mandatory = $true)][string]$Tag
)

$ErrorActionPreference = 'Stop'
$package = Join-Path $PSScriptRoot '..\com.hintdot.unity'
$want = $Tag -replace '^v', ''

$json = [System.IO.File]::ReadAllText((Join-Path $package 'package.json'))
$fromJson = ([regex]::Match($json, '"version"\s*:\s*"([^"]+)"')).Groups[1].Value

$facade = [System.IO.File]::ReadAllText((Join-Path $package 'Runtime\Unity\HintDot.cs'))
$fromCode = ([regex]::Match($facade, 'const string Version = "([^"]+)"')).Groups[1].Value

$failed = $false
if ($fromJson -ne $want) {
    Write-Host "package.json has $fromJson, the tag $Tag."
    $failed = $true
}
if ($fromCode -ne $want) {
    Write-Host "HintDot.Version is $fromCode, the tag $Tag."
    $failed = $true
}
if ($failed) {
    exit 1
}
Write-Host "The tag $Tag is the version in the code."
