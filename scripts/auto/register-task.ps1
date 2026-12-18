# Registers the Windows scheduled task "KickOff auto dev".
# Fires 5 minutes after you log in and 5 minutes after you unlock the PC (which also covers waking from sleep).
# The runner itself enforces the daily cap, so frequent unlocks cost nothing.
#
# Install:    powershell -ExecutionPolicy Bypass -File scripts\auto\register-task.ps1
# Remove:     Unregister-ScheduledTask -TaskName 'KickOff auto dev' -Confirm:$false
# Pause:      New-Item "$env:LOCALAPPDATA\KickOffAuto\PAUSE"      (delete it to resume)

$runner = Join-Path $PSScriptRoot 'kickoff-auto.ps1'
$user   = "$env:USERDOMAIN\$env:USERNAME"

$action = New-ScheduledTaskAction -Execute 'powershell.exe' `
    -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$runner`""

$logon = New-ScheduledTaskTrigger -AtLogOn -User $user
$logon.Delay = 'PT5M'

$class  = Get-CimClass -Namespace 'Root/Microsoft/Windows/TaskScheduler' -ClassName 'MSFT_TaskSessionStateChangeTrigger'
$unlock = New-CimInstance -CimClass $class -ClientOnly
$unlock.StateChange = 8          # session unlock
$unlock.UserId      = $user
$unlock.Delay       = 'PT5M'
$unlock.Enabled     = $true

# Defaults already refuse to start on battery and stop if the PC goes on battery.
$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -MultipleInstances IgnoreNew `
    -ExecutionTimeLimit (New-TimeSpan -Minutes 60)

$principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited

Register-ScheduledTask -TaskName 'KickOff auto dev' -Action $action -Trigger @($logon, $unlock) `
    -Settings $settings -Principal $principal -Force `
    -Description 'Runs one KickOff roadmap task with Claude Code when the PC is in use. Limits live in kickoff-auto.ps1.'

Write-Host "Registered. Logs: $env:LOCALAPPDATA\KickOffAuto\logs\auto.log"
