# Shared by run-tests.ps1 and build-webgl.ps1. Dot-source it; do not run it directly.

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$LogDir = Join-Path $ProjectRoot 'Logs'

# Stops with a clear message if Unity cannot be run against this project.
function Assert-UnityReady {
    if (-not $env:UNITY_EXE) {
        Write-Host 'ERROR: UNITY_EXE is not set. Point it at Unity.exe of the 6000.0.69f1 editor.'
        exit 1
    }
    if (-not (Test-Path -LiteralPath $env:UNITY_EXE -PathType Leaf)) {
        Write-Host "ERROR: UNITY_EXE does not point at a file: $env:UNITY_EXE"
        exit 1
    }

    # The open Editor holds Temp/UnityLockfile. A leftover file from a crash is not locked.
    $lock = Join-Path $ProjectRoot 'Temp\UnityLockfile'
    if (Test-Path -LiteralPath $lock) {
        try {
            [System.IO.File]::Open($lock, 'Open', 'ReadWrite', 'None').Close()
        }
        catch {
            Write-Host 'ERROR: The Unity Editor has this project open. Close it and run the script again.'
            exit 1
        }
    }

    if (-not (Test-Path -LiteralPath $LogDir)) {
        New-Item -ItemType Directory -Path $LogDir | Out-Null
    }
}

# Runs Unity in batchmode on this project, waits for it and returns its exit code.
function Invoke-Unity {
    param([string]$LogFile, [string[]]$Arguments)

    if (Test-Path -LiteralPath $LogFile) { Remove-Item -LiteralPath $LogFile -Force }

    $all = @('-batchmode', '-nographics', '-projectPath', "`"$ProjectRoot`"", '-logFile', "`"$LogFile`"") + $Arguments
    $process = Start-Process -FilePath $env:UNITY_EXE -ArgumentList $all -PassThru -NoNewWindow
    # Reading Handle now keeps ExitCode available. Start-Process -Wait is avoided because
    # it also waits for helper processes that Unity leaves running.
    $null = $process.Handle
    $process.WaitForExit()
    return $process.ExitCode
}

function Show-LogTail {
    param([string]$LogFile, [int]$Lines = 60)

    if (-not (Test-Path -LiteralPath $LogFile)) {
        Write-Host "No log file was written: $LogFile"
        return
    }

    $errors = Select-String -LiteralPath $LogFile -Pattern 'error CS\d+' |
        ForEach-Object { $_.Line } | Select-Object -Unique
    if ($errors) {
        Write-Host '--- Compile errors ---'
        $errors | ForEach-Object { Write-Host $_ }
    }

    Write-Host "--- Last $Lines lines of $LogFile ---"
    Get-Content -LiteralPath $LogFile -Tail $Lines | ForEach-Object { Write-Host $_ }
}
