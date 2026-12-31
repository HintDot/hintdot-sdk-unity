<#
.SYNOPSIS
  Runs the play-mode tests of the Feedback Form sample (tests/FeedbackForm). Unity compiles no sample inside its
  package, so the script makes an empty project with the package, a copy of the sample and the tests, and runs it.

.PARAMETER Editor
  The Unity.exe to run. Unity 2022.3 tests the legacy input manager, Unity 6 the Input System.

.PARAMETER Project
  Where the project goes. A folder that exists is used again, which saves the first import.

.EXAMPLE
  scripts/test-sample.ps1 -Editor "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -Project $env:TEMP\hintdot-sample
#>
param(
    [Parameter(Mandatory = $true)][string]$Editor,
    [Parameter(Mandatory = $true)][string]$Project
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$package = (Join-Path $root 'com.hintdot.unity') -replace '\\', '/'
$legacy = (Get-Item $Editor).VersionInfo.ProductVersion -like '2022.*'

function Invoke-Editor([string[]]$Arguments, [string]$Log) {
    $all = @('-batchmode', '-projectPath', "`"$Project`"", '-logFile', "`"$Log`"") + $Arguments
    $run = Start-Process -FilePath $Editor -ArgumentList $all -PassThru -Wait
    return $run.ExitCode
}

New-Item -ItemType Directory -Force "$Project\Assets", "$Project\Packages", "$Project\ProjectSettings" | Out-Null
$Project = (Resolve-Path $Project).Path
if ($legacy) {
    $ui = '"com.unity.ugui": "1.0.0", "com.unity.textmeshpro": "3.0.7", "com.unity.test-framework": "1.1.33"'
    $handler = 0
} else {
    $ui = '"com.unity.ugui": "2.0.0", "com.unity.inputsystem": "1.20.1", "com.unity.test-framework": "1.6.0"'
    $handler = 1
}
$modules = '"com.unity.modules.imageconversion": "1.0.0", "com.unity.modules.screencapture": "1.0.0", "com.unity.modules.unitywebrequest": "1.0.0"'
[System.IO.File]::WriteAllText("$Project\Packages\manifest.json",
    "{ `"dependencies`": { `"com.hintdot.unity`": `"file:$package`", $ui, $modules } }")
if (-not (Test-Path "$Project\ProjectSettings\ProjectSettings.asset")) {
    [System.IO.File]::WriteAllText("$Project\ProjectSettings\ProjectSettings.asset",
        "%YAML 1.1`n%TAG !u! tag:unity3d.com,2011:`n--- !u!129 &1`nPlayerSettings:`n  activeInputHandler: $handler`n")
}

# The sample and the tests are copied anew each time, so a deleted file does not stay.
foreach ($part in @(@("$root\com.hintdot.unity\Samples~\FeedbackForm", 'FeedbackForm'), @("$root\tests\FeedbackForm", 'FeedbackFormTests'))) {
    $target = "$Project\Assets\$($part[1])"
    if (Test-Path $target) {
        Remove-Item -Recurse -Force $target
    }
    Copy-Item -Recurse $part[0] $target
}

if (-not (Test-Path "$Project\Assets\TextMesh Pro")) {
    # TextMesh Pro has no font before its essentials are imported, and a field without a font takes no typing.
    Invoke-Editor @('-quit') "$Project\packages.log" | Out-Null
    $essentials = Get-ChildItem "$Project\Library\PackageCache" -Recurse -Filter 'TMP Essential Resources.unitypackage' -ErrorAction SilentlyContinue |
        Select-Object -First 1
    if ($null -eq $essentials) {
        $essentials = Get-ChildItem "$(Split-Path $Editor)\Data\Resources\PackageManager\BuiltInPackages\com.unity.ugui" -Recurse -Filter 'TMP Essential Resources.unitypackage' |
            Select-Object -First 1
    }
    Invoke-Editor @('-quit', '-importPackage', "`"$($essentials.FullName)`"") "$Project\import.log" | Out-Null
}

$results = "$Project\results.xml"
if (Test-Path $results) {
    Remove-Item $results
}
$code = Invoke-Editor @('-runTests', '-testPlatform', 'PlayMode', '-assemblyNames', 'HintDot.Samples.FeedbackForm.Tests', '-testResults', "`"$results`"") "$Project\tests.log"
if (-not (Test-Path $results)) {
    Write-Host "No test ran: see $Project\tests.log"
    exit 1
}
$xml = [xml][System.IO.File]::ReadAllText($results)
foreach ($case in $xml.SelectNodes('//test-case')) {
    Write-Host "$($case.result) $($case.name)"
    if ($case.result -ne 'Passed') {
        Write-Host $case.failure.message.InnerText
    }
}
if ($xml.SelectNodes('//test-case').Count -eq 0) {
    Write-Host 'No test was found.'
    exit 1
}
exit $code
