<#
.SYNOPSIS
  Builds HintDot.Core from a checkout of HintDot/hintdot-sdk-csharp and copies the DLL, its XML docs
  and its PDB into the Unity package (com.hintdot.unity/Runtime/Plugins). The .meta files there stay
  as they are, so Unity keeps the same GUIDs and import settings.

.PARAMETER CoreRepo
  The hintdot-sdk-csharp checkout. Default: a sibling folder of this repository.

.PARAMETER Dotnet
  dotnet.exe to build with. Default: the one on PATH, else the SDK bundled with Unity 6.6.
#>
param(
    [string]$CoreRepo = (Join-Path $PSScriptRoot '..\..\hintdot-sdk-csharp'),
    [string]$Dotnet = ''
)

$ErrorActionPreference = 'Stop'

if (-not $Dotnet) {
    $onPath = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($onPath) {
        $Dotnet = $onPath.Source
    } else {
        $Dotnet = 'C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Data\DotNetSdk\dotnet.exe'
    }
}

$project = Join-Path $CoreRepo 'src\HintDot.Core\HintDot.Core.csproj'
if (-not (Test-Path $project)) {
    throw "HintDot.Core.csproj not found under $CoreRepo"
}

& $Dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE"
}

$output = Join-Path $CoreRepo 'src\HintDot.Core\bin\Release\netstandard2.1'
$plugins = Join-Path $PSScriptRoot '..\com.hintdot.unity\Runtime\Plugins'
foreach ($name in 'HintDot.Core.dll', 'HintDot.Core.xml', 'HintDot.Core.pdb') {
    Copy-Item (Join-Path $output $name) (Join-Path $plugins $name) -Force
}

# A checkout without commits has no HEAD. The copy is done either way.
$commit = 'none'
try {
    $head = & git -C $CoreRepo rev-parse --short HEAD 2>$null
    if ($LASTEXITCODE -eq 0) { $commit = $head }
} catch {}
Write-Host "HintDot.Core copied from $CoreRepo (commit $commit)."
