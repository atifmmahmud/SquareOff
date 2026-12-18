<#
.SYNOPSIS
  Builds the WebGL release into Builds/WebGL/kickoff/.

.DESCRIPTION
  Uses $env:UNITY_EXE and KickOff.Editor.BuildScript.BuildWebGL. Exits with Unity's exit
  code and prints the end of the log on failure. The Unity Editor must not have the
  project open. Log: Logs/build-webgl.log.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts/build-webgl.ps1
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'unity-common.ps1')

Assert-UnityReady
$log = Join-Path $LogDir 'build-webgl.log'
$output = Join-Path $ProjectRoot 'Builds\WebGL\kickoff'

Write-Host 'Building WebGL (this can take 10 minutes or more)...'
$code = Invoke-Unity -LogFile $log -Arguments @(
    '-quit', '-buildTarget', 'WebGL', '-executeMethod', 'KickOff.Editor.BuildScript.BuildWebGL')

if ($code -eq 0 -and (Test-Path -LiteralPath (Join-Path $output 'index.html'))) {
    $files = Get-ChildItem -LiteralPath $output -Recurse -File
    $bytes = ($files | Measure-Object -Property Length -Sum).Sum
    Write-Host ('Built {0} ({1} files, {2:N1} MB).' -f $output, $files.Count, ($bytes / 1MB))
    exit 0
}

if ($code -eq 0) { $code = 1 }
Show-LogTail -LogFile $log
Write-Host "FAIL (exit code $code)"
exit $code
