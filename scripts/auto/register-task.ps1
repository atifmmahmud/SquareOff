# Registers (or replaces) the Windows scheduled task "KickOff auto dev".
# Runs kickoff-auto.ps1 every night at 1:00 AM, waking the PC from sleep if needed.
# The runner works until 8:00 AM and writes the report the 8 AM cloud task reads.
#
# Install:  powershell -ExecutionPolicy Bypass -File scripts\auto\register-task.ps1
# Remove:   Unregister-ScheduledTask -TaskName 'KickOff auto dev' -Confirm:$false
# Pause:    New-Item D:\Dev\SquareOff\_kickoff-auto\PAUSE      (delete it to resume)
#
# Stay signed in overnight (lock the PC or let it sleep, do not sign out),
# and make sure "Allow wake timers" is Enabled in Power Options > Advanced settings > Sleep.

$runner = Join-Path $PSScriptRoot 'kickoff-auto.ps1'
$user   = "$env:USERDOMAIN\$env:USERNAME"

$action = New-ScheduledTaskAction -Execute 'powershell.exe' `
    -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$runner`""

$trigger = New-ScheduledTaskTrigger -Daily -At '1:00AM'

# Defaults already refuse to start on battery and stop if the PC switches to battery.
$settings = New-ScheduledTaskSettingsSet -WakeToRun -StartWhenAvailable -MultipleInstances IgnoreNew `
    -ExecutionTimeLimit (New-TimeSpan -Hours 7 -Minutes 30)

$principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited

Register-ScheduledTask -TaskName 'KickOff auto dev' -Action $action -Trigger $trigger `
    -Settings $settings -Principal $principal -Force `
    -Description 'Runs KickOff roadmap tasks with Claude Code from 1 AM to 8 AM. Limits live in kickoff-auto.ps1.'

Write-Host 'Registered: nightly at 1:00 AM. Reports: D:\Dev\SquareOff\_kickoff-auto\reports'
