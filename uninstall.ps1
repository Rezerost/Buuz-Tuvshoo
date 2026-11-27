# Removes the layout and the helper. Run: powershell -ExecutionPolicy Bypass -File uninstall.ps1
param([switch]$AdminOnly)
$ErrorActionPreference = 'Stop'
$klid = 'a0060450'
$root = 'HKLM:\SYSTEM\CurrentControlSet\Control\Keyboard Layouts'
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole('Administrator')

if ($AdminOnly) {
    if (-not $isAdmin) { throw 'Run as administrator.' }
    if ((Test-Path "$root\$klid") -and ((Get-ItemProperty "$root\$klid").'Layout File' -eq 'BuuzPh.dll')) {
        Remove-Item "$root\$klid" -Recurse -Force
    }
    # a DLL still loaded by an open app cannot be deleted; it goes away after sign-out
    foreach ($d in "$env:windir\System32", "$env:windir\SysWOW64") {
        Remove-Item (Join-Path $d 'BuuzPh.dll*') -Force -ErrorAction SilentlyContinue
    }
    return
}

Get-Process BuuzHelper -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'BuuzHelper' -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:LOCALAPPDATA 'BuuzHelper') -Recurse -Force -ErrorAction SilentlyContinue

$list = Get-WinUserLanguageList
foreach ($l in $list) { [void]$l.InputMethodTips.Remove("0450:$($klid.ToUpper())") }
Set-WinUserLanguageList $list -Force -WarningAction SilentlyContinue

if ($isAdmin) { & $PSCommandPath -AdminOnly } else {
    Start-Process powershell -Verb RunAs -Wait -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-AdminOnly'
}
Write-Host 'Removed. Sign out and back in to finish.'
