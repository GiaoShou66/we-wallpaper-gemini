# Makes a small Steam library with FakeEngine and some wallpapers, and starts FakeEngine.
# Only for GitHub, because it changes where Windows finds Steam.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'This would hide your real Steam library.' }

$steam = "$env:RUNNER_TEMP\steam"
$engine = "$steam\steamapps\common\wallpaper_engine"
$workshop = "$steam\steamapps\workshop\content\431960"
New-Item $engine, $workshop -ItemType Directory | Out-Null
Copy-Item "$PSScriptRoot\bin\Release\net10.0-windows\*" $engine -Recurse

$types = 'video', 'video', 'scene', 'web'
for ($i = 1; $i -le $types.Count; $i++) {
    $folder = New-Item "$workshop\$i" -ItemType Directory
    @{ type = $types[$i - 1]; title = "Stripes $i"; file = 'stripes'; preview = 'preview.png' } |
        ConvertTo-Json | Set-Content "$folder\project.json"
    Set-Content "$folder\stripes" ('x' * $i) # another size for each, because the test sorts them by size
    Copy-Item "$PSScriptRoot\..\..\..\docs\library.png" "$folder\preview.png"
}

# The wallpaper of the desktop. Wallpaper Engine writes paths with forward slashes.
$monitor = @{ file = "$workshop\2\stripes".Replace('\', '/') }
@{ $env:USERNAME = @{ general = @{ wallpaperconfig = @{ selectedwallpapers = @{ Monitor0 = $monitor } } } } } |
    ConvertTo-Json -Depth 9 | Set-Content "$engine\config.json"

New-Item HKCU:\Software\Valve\Steam -Force | Out-Null
Set-ItemProperty HKCU:\Software\Valve\Steam SteamPath $steam.Replace('\', '/')
Start-Process "$engine\wallpaper64.exe"
