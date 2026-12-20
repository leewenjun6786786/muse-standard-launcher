# Creates a desktop shortcut "Muse (Standard)" that launches MuseStandard.exe
# Run from the folder containing MuseStandard.exe:
#   powershell -ExecutionPolicy Bypass -File Create-Shortcut.ps1

$exe = Join-Path $PSScriptRoot 'MuseStandard.exe'
if (-not (Test-Path $exe)) {
    Write-Host "MuseStandard.exe not found next to this script. Build it first (build.bat)." -ForegroundColor Red
    exit 1
}

$desktop = [Environment]::GetFolderPath('Desktop')
$lnkPath = Join-Path $desktop 'Muse (Standard).lnk'

$shell = New-Object -ComObject WScript.Shell
$lnk = $shell.CreateShortcut($lnkPath)
$lnk.TargetPath = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
$lnk.Arguments = "-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -Command `"Start-Process -FilePath '$exe'`""
$lnk.WorkingDirectory = $PSScriptRoot
$lnk.Description = 'Launch Muse at standard (non-elevated) privilege. Quit Muse from the tray first if it auto-started.'

# Use the Muse app icon if the Store package is present
$musePkg = Get-ChildItem "$env:ProgramFiles\WindowsApps" -Directory -Filter 'Facebook.Muse_*' -ErrorAction SilentlyContinue | Select-Object -First 1
if ($musePkg) {
    $iconExe = Join-Path $musePkg.FullName 'Muse.Root.exe'
    if (Test-Path $iconExe) { $lnk.IconLocation = $iconExe }
}

$lnk.Save()
Write-Host "Shortcut created: $lnkPath"
