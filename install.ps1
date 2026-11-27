# Installs the "Mongolian Phonetic (Buuz-style)" keyboard layout and the tray helper for the current user.
# Run:  powershell -ExecutionPolicy Bypass -File install.ps1     (asks for admin once, to register the layout)
param([switch]$AdminOnly)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$klid = 'a0060450'
$root = 'HKLM:\SYSTEM\CurrentControlSet\Control\Keyboard Layouts'
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole('Administrator')

if ($AdminOnly) {
    if (-not $isAdmin) { throw 'Run as administrator.' }
    if ((Test-Path "$root\$klid") -and ((Get-ItemProperty "$root\$klid").'Layout File' -ne 'BuuzPh.dll')) {
        throw "Keyboard layout id $klid is already used by another layout."
    }
    $stamp = Get-Date -Format yyyyMMddHHmmss
    foreach ($p in @(@("$env:windir\System32", 'x64'), @("$env:windir\SysWOW64", 'x86'))) {
        $dst = Join-Path $p[0] 'BuuzPh.dll'
        if (Test-Path $dst) { Rename-Item $dst "BuuzPh.dll.old$stamp" } # a loaded DLL can be renamed, not overwritten
        Copy-Item (Join-Path $here "dist\$($p[1])\BuuzPh.dll") $dst -Force
    }
    $layoutId = $null
    if (Test-Path "$root\$klid") { $layoutId = (Get-ItemProperty "$root\$klid").'Layout Id' }
    if (-not $layoutId) {
        $max = (Get-ChildItem $root | ForEach-Object { (Get-ItemProperty $_.PSPath).'Layout Id' } |
            Where-Object { $_ } | ForEach-Object { [Convert]::ToInt32($_, 16) } | Measure-Object -Maximum).Maximum
        $layoutId = '{0:x4}' -f ([int]$max + 1)
    }
    New-Item "$root\$klid" -Force | Out-Null
    Set-ItemProperty "$root\$klid" -Name 'Layout File' -Value 'BuuzPh.dll'
    Set-ItemProperty "$root\$klid" -Name 'Layout Text' -Value 'Mongolian Phonetic (Buuz-style)'
    Set-ItemProperty "$root\$klid" -Name 'Layout Id' -Value $layoutId
    return
}

# 1. register the layout (needs admin)
if ($isAdmin) { & $PSCommandPath -AdminOnly } else {
    Start-Process powershell -Verb RunAs -Wait -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-AdminOnly'
}
if (-not (Test-Path "$root\$klid")) { throw 'Layout was not registered (admin prompt declined?).' }

# 2. add it to the user's input languages
$list = Get-WinUserLanguageList
$mn = $list | Where-Object LanguageTag -eq 'mn-Cyrl'
if (-not $mn) { $mn = (New-WinUserLanguageList 'mn-Cyrl')[0]; $list.Add($mn) }
if ($mn.InputMethodTips -notcontains "0450:$($klid.ToUpper())") { [void]$mn.InputMethodTips.Add("0450:$($klid.ToUpper())") }
Set-WinUserLanguageList $list -Force -WarningAction SilentlyContinue

# 3. install the helper and start it at login
$dir = Join-Path $env:LOCALAPPDATA 'BuuzHelper'
Get-Process BuuzHelper -ErrorAction SilentlyContinue | Stop-Process -Force
New-Item -ItemType Directory -Force $dir | Out-Null
Copy-Item (Join-Path $here 'dist\BuuzHelper.exe') $dir -Force
Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'BuuzHelper' -Value "`"$dir\BuuzHelper.exe`""
Start-Process "$dir\BuuzHelper.exe"

Write-Host 'Done. Sign out and back in once, then pick "Mongolian Phonetic (Buuz-style)" with Win+Space.'
