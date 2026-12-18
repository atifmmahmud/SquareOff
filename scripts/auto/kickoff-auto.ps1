# KickOff unattended runner.
# Runs ONE roadmap task with Claude Code headless, only if every guard passes.
# Triggered by Windows Task Scheduler at logon and unlock (see register-task.ps1).
# Run by hand with:  powershell -ExecutionPolicy Bypass -File scripts\auto\kickoff-auto.ps1 [-Force]

param([switch]$Force)

# ---------------- Limits (edit these) ----------------
$MaxRunsPerDay       = 2     # at most this many Claude runs per calendar day
$MinHoursBetweenRuns = 4     # and at least this long between them
$MaxTurns            = 60    # Claude Code turn cap per run
$TimeoutMinutes      = 45    # hard kill after this
$MaxBudgetUsd        = 3     # only applied if your claude CLI supports --max-budget-usd
# -----------------------------------------------------

$Repo      = 'D:\Dev\SquareOff'
$StateDir  = Join-Path $env:LOCALAPPDATA 'KickOffAuto'
$LogDir    = Join-Path $StateDir 'logs'
$StateFile = Join-Path $StateDir 'state.json'
$Blocked   = Join-Path $StateDir 'BLOCKED.txt'
$Pause     = Join-Path $StateDir 'PAUSE'
$LockFile  = Join-Path $StateDir 'running.lock'
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

function Log([string]$m) {
    $line = '{0} {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $m
    Add-Content -Path (Join-Path $LogDir 'auto.log') -Value $line
    Write-Host $line
}
function Skip([string]$why) { Log "skip: $why"; exit 0 }

# --- Cheap guards first: none of these spend any usage ---
if (Test-Path $Pause)   { Skip "paused (delete $Pause to resume)" }
if (Test-Path $Blocked) { Skip "waiting on Atif, see $Blocked (delete it once handled)" }

if (Test-Path $LockFile) {
    $age = (Get-Date) - (Get-Item $LockFile).LastWriteTime
    if ($age.TotalMinutes -lt ($TimeoutMinutes + 10)) { Skip 'another run is in progress' }
    Remove-Item $LockFile -Force
}

$state = @{ date = ''; runs = 0; last = '' }
if (Test-Path $StateFile) {
    $j = Get-Content $StateFile -Raw | ConvertFrom-Json
    $state.date = $j.date; $state.runs = [int]$j.runs; $state.last = $j.last
}
$today = Get-Date -Format 'yyyy-MM-dd'
if ($state.date -ne $today) { $state.date = $today; $state.runs = 0 }

if (-not $Force) {
    if ($state.runs -ge $MaxRunsPerDay) { Skip "daily cap reached ($MaxRunsPerDay runs)" }
    if ($state.last) {
        $since = (Get-Date) - [datetime]$state.last
        if ($since.TotalHours -lt $MinHoursBetweenRuns) { Skip ('last run {0:N1} h ago' -f $since.TotalHours) }
    }
}

$batt = Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue
if ($batt -and $batt.BatteryStatus -eq 1) { Skip 'on battery' }

if (Get-Process -Name 'Unity' -ErrorAction SilentlyContinue) { Skip 'Unity Editor is open (batchmode tests need it closed)' }

foreach ($c in 'git', 'gh') {
    if (-not (Get-Command $c -ErrorAction SilentlyContinue)) { Skip "$c not found on PATH" }
}
$claude = Get-Command 'claude.exe', 'claude.cmd' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $claude) { Skip 'claude not found on PATH' }

try { Invoke-WebRequest -Uri 'https://api.github.com' -Method Head -UseBasicParsing -TimeoutSec 10 | Out-Null }
catch { Skip 'offline' }

Push-Location $Repo
try {
    $branch = (git rev-parse --abbrev-ref HEAD).Trim()
    if ($branch -ne 'develop') { Skip "repo is on '$branch', not develop (leaving your work alone)" }
    if (git status --porcelain) { Skip 'working tree has uncommitted changes (leaving your work alone)' }
} finally { Pop-Location }

# --- All guards passed: count the run before starting it ---
$state.runs += 1
$state.last = (Get-Date).ToString('o')
$state | ConvertTo-Json | Set-Content $StateFile
New-Item -ItemType File -Force -Path $LockFile | Out-Null

$prompt = 'Unattended run, nobody is watching. Act as kickoff-lead and do exactly ONE task using the One task loop in docs/process/WORKFLOW.md, obeying its Unattended mode section. Your final line must start with KICKOFF-DONE: or KICKOFF-BLOCKED: or KICKOFF-IDLE: followed by one sentence.'

$cliArgs = @(
    '-p', $prompt,
    '--max-turns', "$MaxTurns",
    '--permission-mode', 'acceptEdits',
    '--allowedTools', 'Read,Grep,Glob,Edit,Write,Task,Agent,TodoWrite,Bash(git:*),Bash(gh:*),Bash(powershell:*),Bash(pwsh:*),Bash(python:*)'
)
$help = (& $claude.Source --help 2>&1) -join "`n"
if ($help -match '--max-budget-usd') { $cliArgs += @('--max-budget-usd', "$MaxBudgetUsd") }

$argLine = ($cliArgs | ForEach-Object { if ($_ -match '[\s,()]') { '"' + $_ + '"' } else { $_ } }) -join ' '
$out = Join-Path $LogDir ('run-{0}.log' -f (Get-Date -Format 'yyyyMMdd-HHmm'))

Log "run $($state.runs)/$MaxRunsPerDay today, output -> $out"
try {
    $p = Start-Process -FilePath $claude.Source -ArgumentList $argLine -WorkingDirectory $Repo `
        -NoNewWindow -PassThru -RedirectStandardOutput $out -RedirectStandardError "$out.err"
    if (-not $p.WaitForExit($TimeoutMinutes * 60 * 1000)) {
        & taskkill /PID $p.Id /T /F | Out-Null
        Log "timed out after $TimeoutMinutes min, killed"
    }

    $last = Get-Content $out -ErrorAction SilentlyContinue | Where-Object { $_ -match '^KICKOFF-(DONE|BLOCKED|IDLE):' } | Select-Object -Last 1
    if (-not $last) { $last = 'KICKOFF-BLOCKED: run ended without a status line, check the log' }
    Log $last
    if ($last -match '^KICKOFF-(BLOCKED|IDLE):') {
        Set-Content -Path $Blocked -Value "$last`r`nLog: $out`r`nDelete this file when handled to let runs resume."
    }
} finally {
    Remove-Item $LockFile -Force -ErrorAction SilentlyContinue
}
