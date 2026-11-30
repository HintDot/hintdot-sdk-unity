<#
.SYNOPSIS
  Builds HintDot.Core from a release tag of HintDot/hintdot-sdk-csharp and copies the DLL, its XML docs
  and its PDB into the Unity package (com.hintdot.unity/Runtime/Plugins). The .meta files there stay
  as they are, so Unity keeps the same GUIDs and import settings.

.DESCRIPTION
  The tag is cloned from GitHub into a temporary folder, so the build never sees a local checkout:
  no uncommitted edits, no CRLF, no unpushed commits. Source Link in the PDB then points at the
  tagged commit on GitHub. Before copying, the script checks the PDB: Source Link names the full
  commit hash, and the SHA-256 of every src/**/*.cs of that commit is in the PDB. If a check fails,
  nothing is copied.

.PARAMETER Ref
  The core's tag to build, such as v0.1.0-rc.1. Required. Building from GitHub needs the network.

.PARAMETER Dotnet
  dotnet.exe to build with. Default: the one on PATH, else the SDK bundled with Unity 6.6.
#>
param(
    [Parameter(Mandatory = $true)][string]$Ref,
    [string]$Dotnet = ''
)

$ErrorActionPreference = 'Stop'
$coreUrl = 'https://github.com/HintDot/hintdot-sdk-csharp'

if (-not $Dotnet) {
    $onPath = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($onPath) {
        $Dotnet = $onPath.Source
    } else {
        $Dotnet = 'C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Data\DotNetSdk\dotnet.exe'
    }
}

function Test-BytesContain([byte[]]$haystack, [byte[]]$needle) {
    $first = $needle[0]
    $last = $haystack.Length - $needle.Length
    for ($i = [Array]::IndexOf($haystack, $first); $i -ge 0 -and $i -le $last; $i = [Array]::IndexOf($haystack, $first, $i + 1)) {
        $match = $true
        for ($j = 1; $j -lt $needle.Length; $j++) {
            if ($haystack[$i + $j] -ne $needle[$j]) { $match = $false; break }
        }
        if ($match) { return $true }
    }
    return $false
}

$work = Join-Path ([IO.Path]::GetTempPath()) ("hintdot-core-" + [Guid]::NewGuid().ToString('N'))
try {
    # Windows PowerShell 5.1 turns any stderr line of a native command into a terminating error under
    # 'Stop', and git warns on stderr when it clones an annotated tag. The exit code decides instead.
    $ErrorActionPreference = 'Continue'
    & git clone -q -c core.autocrlf=false --branch $Ref $coreUrl $work 2>&1 | ForEach-Object { Write-Host "$_" }
    $cloneExit = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($cloneExit -ne 0) { throw "git clone of $Ref failed with exit code $cloneExit" }
    if (-not (& git -C $work tag --list $Ref)) { throw "$Ref is not a tag of $coreUrl" }
    $commit = (& git -C $work rev-parse HEAD).Trim()

    & $Dotnet build (Join-Path $work 'src\HintDot.Core\HintDot.Core.csproj') -c Release
    if ($LASTEXITCODE -ne 0) { throw "dotnet build failed with exit code $LASTEXITCODE" }
    $output = Join-Path $work 'src\HintDot.Core\bin\Release\netstandard2.1'

    $pdb = [IO.File]::ReadAllBytes((Join-Path $output 'HintDot.Core.pdb'))
    $sourceLink = [Text.Encoding]::UTF8.GetBytes("HintDot/hintdot-sdk-csharp/$commit/")
    if (-not (Test-BytesContain $pdb $sourceLink)) {
        throw "Source Link in the PDB does not name commit $commit"
    }

    $sha = [Security.Cryptography.SHA256]::Create()
    $sources = & git -C $work ls-files -- 'src/*.cs'
    foreach ($path in $sources) {
        $hash = $sha.ComputeHash([IO.File]::ReadAllBytes((Join-Path $work $path)))
        if (-not (Test-BytesContain $pdb $hash)) {
            throw "The PDB does not hold the checksum of $path at $commit"
        }
    }

    $plugins = Join-Path $PSScriptRoot '..\com.hintdot.unity\Runtime\Plugins'
    foreach ($name in 'HintDot.Core.dll', 'HintDot.Core.xml', 'HintDot.Core.pdb') {
        Copy-Item (Join-Path $output $name) (Join-Path $plugins $name) -Force
    }
    Write-Host "HintDot.Core $Ref (commit $commit) copied, $($sources.Count) sources checked in the PDB."
} finally {
    if (Test-Path $work) { Remove-Item -Recurse -Force $work }
}
