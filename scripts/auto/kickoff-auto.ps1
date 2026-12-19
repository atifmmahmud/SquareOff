# KickOff overnight runner.
# Started by Windows Task Scheduler at 1:00 AM (see register-task.ps1).
# Runs roadmap tasks one after another with Claude Code headless until 8:00 AM,
# then writes _kickoff-auto\reports\night-YYYY-MM-DD.md for the morning report.
#
# Test by hand (ignores the time window, does at most one task):
#   powershell -ExecutionPolicy Bypass -File scripts\auto\kickoff-auto.ps1 -Force

param([switch]$Force)

# ---------------- Limits (edit these) ----------------
$WindowStart      = '01:00'   # nothing runs before this
$LastStartBefore  = '07:15'   # no new task starts after this, so the last one ends by 8:00
$MaxTasksPerNight = 8         # safety cap on usage per night
$MaxTurns         = 60        # Claude Code turn cap per task
$TimeoutMinutes   = 45        # hard kill per task
$MaxBudgetUsd     = 3         # per task, only if your claude CLI supports --max-budget-usd
$Model            = 'sonnet'  # cheaper than Opus on usage; 'opus' for harder milestones
# -----------------------------------------------------

$Repo     = 'D:\Dev\SquareOff'
$Out      = Join-Path $Repo '_kickoff-auto'
$Logs     = Join-Path $Out 'logs'
$Reports  = Join-Path $Out 'reports'
$Blocked  = Join-Path $Out 'BLOCKED.txt'
$Pause    = Join-Path $Out 'PAUSE'
$LockFile = Join-Path $Out 'running.lock'
New-Item -ItemType Directory -Force -Path $Logs, $Reports | Out-Null

# Keep _kickoff-auto out of git status without touching .gitignore
$exclude = Join-Path $Repo '.git\info\exclude'
if (-not (Select-String -Path $exclude -SimpleMatch '/_kickoff-auto/' -Quiet -ErrorAction SilentlyContinue)) {
    Add-Content -Path $exclude -Value '/_kickoff-auto/'
}

$night      = Get-Date -Format 'yyyy-MM-dd'
$nightStart = Get-Date
$events     = New-Object System.Collections.Generic.List[string]

function Log([string]$m) {
    $line = '{0} {1}' -f (Get-Date -Format 'HH:mm'), $m
    Add-Content -Path (Join-Path $Logs 'auto.log') -Value "$night $line"
    $events.Add($line)
    Write-Host $line
}
function At([string]$hhmm) { [datetime]::ParseExact("$night $hhmm", 'yyyy-MM-dd HH:mm', $null) }

if (-not $Force) {
    $now = Get-Date
    if ($now -lt (At $WindowStart) -or $now -ge (At $LastStartBefore)) {
        Add-Content -Path (Join-Path $Logs 'auto.log') -Value ("$night {0} started outside the overnight window, nothing to do" -f (Get-Date -Format 'HH:mm'))
        exit 0
    }
} else {
    $MaxTasksPerNight = 1
}

if (Test-Path $LockFile) {
    $age = (Get-Date) - (Get-Item $LockFile).LastWriteTime
    if ($age.TotalHours -lt 8) { exit 0 }
    Remove-Item $LockFile -Force
}
New-Item -ItemType File -Force -Path $LockFile | Out-Null

# Keep the PC awake while this runs (ES_CONTINUOUS | ES_SYSTEM_REQUIRED)
Add-Type -Namespace KickOff -Name Power -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint esFlags);'
[KickOff.Power]::SetThreadExecutionState([uint32]2147483649) | Out-Null

function Check-Guards {
    if (Test-Path $Pause)   { return "paused (delete $Pause to resume)" }
    if (Test-Path $Blocked) { return 'waiting on Atif: ' + (Get-Content $Blocked -TotalCount 1) }
    $batt = Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue
    if ($batt -and $batt.BatteryStatus -eq 1) { return 'PC is on battery' }
    if (Get-Process -Name 'Unity' -ErrorAction SilentlyContinue) { return 'Unity Editor was left open' }
    try { Invoke-WebRequest -Uri 'https://api.github.com' -Method Head -UseBasicParsing -TimeoutSec 15 | Out-Null }
    catch { return 'no internet connection' }
    Push-Location $Repo
    try {
        $b = (git rev-parse --abbrev-ref HEAD).Trim()
        if ($b -ne 'develop') { return "repo is on '$b', not develop" }
        if (git status --porcelain) { return 'repo has uncommitted changes' }
    } finally { Pop-Location }
    return $null
}

# Delete local branches whose GitHub branch was deleted after merge (never develop or main)
function Prune-Branches {
    Push-Location $Repo
    try {
        git fetch --prune --quiet 2>$null
        foreach ($line in (git branch -vv)) {
            if ($line -match '^\s+(\S+)\s+\S+\s+\[[^\]]*: gone\]') {
                $name = $Matches[1]
                if ($name -notin @('develop', 'main')) {
                    git branch -D $name 2>$null | Out-Null
                    Log "deleted merged local branch $name"
                }
            }
        }
    } finally { Pop-Location }
}

$claude = Get-Command 'claude.exe', 'claude.cmd' -ErrorAction SilentlyContinue | Select-Object -First 1
$prompt = 'Unattended run, nobody is watching. Act as kickoff-lead and do exactly ONE task using the One task loop in docs/process/WORKFLOW.md, obeying its Unattended mode section. Your final line must start with KICKOFF-DONE: or KICKOFF-BLOCKED: or KICKOFF-IDLE: followed by one sentence that names the task ID and PR link if there is one.'
$cliArgs = @(
    '-p', $prompt,
    '--model', $Model,
    '--max-turns', "$MaxTurns",
    '--permission-mode', 'acceptEdits',
    '--allowedTools', 'Read,Grep,Glob,Edit,Write,Task,Agent,TodoWrite,Bash(git:*),Bash(gh:*),Bash(powershell:*),Bash(pwsh:*),Bash(python:*)'
)
if ($claude) {
    $help = (& $claude.Source --help 2>&1) -join "`n"
    if ($help -match '--max-budget-usd') { $cliArgs += @('--max-budget-usd', "$MaxBudgetUsd") }
}
$argLine = ($cliArgs | ForEach-Object { if ($_ -match '[\s,()]') { '"' + $_ + '"' } else { $_ } }) -join ' '

function Invoke-OneTask([int]$n) {
    $out = Join-Path $Logs ('run-{0}-{1:D2}.log' -f $night, $n)
    $p = Start-Process -FilePath $claude.Source -ArgumentList $argLine -WorkingDirectory $Repo `
        -NoNewWindow -PassThru -RedirectStandardOutput $out -RedirectStandardError "$out.err"
    if (-not $p.WaitForExit($TimeoutMinutes * 60 * 1000)) {
        & taskkill /PID $p.Id /T /F | Out-Null
        return "KICKOFF-BLOCKED: task $n timed out after $TimeoutMinutes min (log $out)"
    }
    $status = Get-Content $out -ErrorAction SilentlyContinue |
        Where-Object { $_ -match '^KICKOFF-(DONE|BLOCKED|IDLE):' } | Select-Object -Last 1
    if ($status) { return $status }
    $all = ((Get-Content $out, "$out.err" -ErrorAction SilentlyContinue) -join "`n")
    if ($all -match '(?i)usage limit|rate limit|limit reached|reached your limit|\b429\b') {
        return 'KICKOFF-LIMIT: Claude usage limit reached'
    }
    return "KICKOFF-BLOCKED: task $n ended without a status line (log $out)"
}

$done = 0
$stopReason = ''
try {
    if (-not $claude) { $stopReason = 'claude not found on PATH' }
    foreach ($c in 'git', 'gh') { if (-not $stopReason -and -not (Get-Command $c -ErrorAction SilentlyContinue)) { $stopReason = "$c not found on PATH" } }

    while (-not $stopReason) {
        if (-not $Force -and (Get-Date) -ge (At $LastStartBefore)) { $stopReason = "window closed (no new tasks after $LastStartBefore)"; break }
        if ($done -ge $MaxTasksPerNight) { $stopReason = "nightly cap of $MaxTasksPerNight tasks reached"; break }
        $why = Check-Guards
        if ($why) { $stopReason = $why; break }
        Prune-Branches

        $done++
        Log "task $done starting"
        $result = Invoke-OneTask $done
        Log $result

        if ($result -match '^KICKOFF-(BLOCKED|IDLE):') {
            Set-Content -Path $Blocked -Encoding UTF8 -Value "$result`r`nDelete this file once handled so overnight runs resume."
            $stopReason = 'stopped, needs Atif'
        } elseif ($result -match '^KICKOFF-LIMIT:') {
            $stopReason = 'Claude usage limit reached, stopped for the night'
        }
    }
    Log "stopped: $stopReason"
}
finally {
    # ---------------- Morning report data ----------------
    Push-Location $Repo
    try {
        $sinceUtc = $nightStart.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
        function PrLines([string[]]$ghArgs) {
            $json = (& gh pr list @ghArgs --json number,title,url 2>$null) -join ''
            if (-not $json) { return @('- none (or gh could not be reached)') }
            $items = @($json | ConvertFrom-Json)
            if ($items.Count -eq 0) { return @('- none') }
            return $items | ForEach-Object { "- #$($_.number) $($_.title): $($_.url)" }
        }
        $milestones = (& gh api 'repos/{owner}/{repo}/milestones?state=open' --jq '.[] | "- \(.title): \(.closed_issues) closed, \(.open_issues) open"' 2>$null)
        if (-not $milestones) { $milestones = @('- no open milestones found') }
        $release = (& gh release view --json tagName,url --jq '"\(.tagName): \(.url)"' 2>$null)
        if (-not $release) { $release = 'no release yet' }
        $head = (git log -1 --format='%h %s' develop 2>$null)
        $repoUrl = (& gh repo view --json url --jq '.url' 2>$null)

        $r = New-Object System.Collections.Generic.List[string]
        $r.Add("# KickOff overnight report, $night")
        $r.Add('')
        $r.Add(('Started {0}, finished {1}. Tasks attempted: {2}. Stopped because: {3}.' -f $nightStart.ToString('HH:mm'), (Get-Date -Format 'HH:mm'), $done, $stopReason))
        $r.Add('')
        $r.Add('## Run log'); $events | ForEach-Object { $r.Add("- $_") }
        $r.Add(''); $r.Add('## Merged into develop overnight'); PrLines @('--state', 'merged', '--base', 'develop', '--search', "merged:>=$sinceUtc") | ForEach-Object { $r.Add($_) }
        $r.Add(''); $r.Add('## Open PRs'); PrLines @('--state', 'open') | ForEach-Object { $r.Add($_) }
        $r.Add(''); $r.Add('## Needs Atif')
        if (Test-Path $Blocked) { $r.Add('- BLOCKED.txt: ' + (Get-Content $Blocked -TotalCount 1)) } else { $r.Add('- runner not blocked') }
        PrLines @('--state', 'open', '--label', 'atif') | ForEach-Object { $r.Add("- PR labelled atif: $($_.TrimStart('- '))") }
        $r.Add(''); $r.Add('## Milestones'); $milestones | ForEach-Object { $r.Add($_) }
        $r.Add(''); $r.Add('## Latest')
        $r.Add("- develop head: $head")
        $r.Add("- Repo: $repoUrl")
        $r.Add("- Latest release: $release")
        $r.Add('- Live page: https://albissus.ca/kickoff/')
        Set-Content -Path (Join-Path $Reports "night-$night.md") -Value $r -Encoding UTF8
    } finally { Pop-Location }

    Remove-Item $LockFile -Force -ErrorAction SilentlyContinue
    [KickOff.Power]::SetThreadExecutionState([uint32]2147483648) | Out-Null
}
