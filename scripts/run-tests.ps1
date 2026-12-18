<#
.SYNOPSIS
  Compiles the project and runs the EditMode tests headless.

.DESCRIPTION
  Uses $env:UNITY_EXE. Exits 0 when the project compiles and no test fails (zero tests
  is a pass). Otherwise exits with Unity's exit code and prints the end of the log.
  The Unity Editor must not have the project open.
  Log: Logs/run-tests.log. Results: Logs/test-results.xml.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts/run-tests.ps1
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'unity-common.ps1')

Assert-UnityReady
$log = Join-Path $LogDir 'run-tests.log'
$results = Join-Path $LogDir 'test-results.xml'
if (Test-Path -LiteralPath $results) { Remove-Item -LiteralPath $results -Force }

Write-Host 'Running EditMode tests...'
# No -quit here: it would close Unity before the tests run. -runTests exits by itself.
$code = Invoke-Unity -LogFile $log -Arguments @(
    '-runTests', '-testPlatform', 'EditMode', '-testResults', "`"$results`"")

$run = $null
if (Test-Path -LiteralPath $results) {
    $run = ([xml](Get-Content -LiteralPath $results -Raw)).'test-run'
    Write-Host "Tests: $($run.total) total, $($run.passed) passed, $($run.failed) failed, $($run.skipped) skipped."
    foreach ($case in $run.SelectNodes("//test-case[@result='Failed']")) {
        Write-Host "FAILED: $($case.fullname)"
        Write-Host $case.failure.message.InnerText
    }
}

if ($code -eq 0 -and $run -and [int]$run.failed -eq 0) {
    Write-Host 'PASS'
    exit 0
}

# Unity can exit 0 without having run anything, so missing results are a failure too.
if ($code -eq 0) { $code = 1 }
Show-LogTail -LogFile $log
Write-Host "FAIL (exit code $code)"
exit $code
