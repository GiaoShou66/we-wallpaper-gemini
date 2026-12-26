# Installs, updates and removes the app without questions, and checks every step.
# Only for GitHub, because it removes an installed app.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'This would remove your installed app.' }

$setup = (Get-Item "$PSScriptRoot\Output\WeWallpaperGemini-Setup-*.exe").FullName
$folder = "$env:LOCALAPPDATA\Programs\WeWallpaperGemini"
$program = "$folder\WeWallpaperGemini.exe"
$status = "$env:USERPROFILE\.we-wallpaper-gemini\status.json"

function Wait-For($name, $condition) {
    for ($i = 0; $i -lt 60; $i++) {
        if (& $condition) { Write-Output "ok    $name"; return }
        Start-Sleep -Milliseconds 500
    }
    throw "FAILED $name"
}

# Not Start-Process -Wait, because that also waits for the app that the installer starts.
function Run-Silent($file) {
    $process = Start-Process $file '/VERYSILENT', '/SUPPRESSMSGBOXES' -PassThru
    if (-not $process.WaitForExit(120000)) { throw "FAILED $file does not end" }
}

function Test-Running {
    return (Test-Path $status) -and (Get-Content $status -Raw | ConvertFrom-Json).running
}

Run-Silent $setup
Wait-For 'the app is installed' { Test-Path $program }
Wait-For 'it is in the Start menu' { Test-Path "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\WeWallpaper for Gemini.lnk" }
Start-Process $program '--tray'
Wait-For 'the installed app runs' { Test-Running }

$before = (Get-Process WeWallpaperGemini).Id
Run-Silent $setup
Wait-For 'an update starts the running app again' {
    $now = Get-Process WeWallpaperGemini -ErrorAction SilentlyContinue
    $now -and $now.Id -ne $before -and (Test-Running)
}

Run-Silent "$folder\unins000.exe"
Wait-For 'the app is removed' { -not (Test-Path $program) }
Wait-For 'it does not run any more' { -not (Get-Process WeWallpaperGemini -ErrorAction SilentlyContinue) }
Wait-For 'the plugin knows that it is gone' { -not (Test-Path $status) }
