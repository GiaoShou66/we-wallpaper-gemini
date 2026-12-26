# Puts a real Electron window beside the window test, as a program with the name Gemini.exe.
# Needs Node.js, and the tests must be built already.
$ErrorActionPreference = 'Stop'
$target = "$PSScriptRoot\..\WindowTest\bin\Release\net10.0-windows\electron-window"
Push-Location $PSScriptRoot
npm install --no-audit --no-fund --no-package-lock
node node_modules/electron/install.js
Pop-Location
if ($LASTEXITCODE -ne 0) { throw 'Electron could not be downloaded.' }
Copy-Item "$PSScriptRoot\node_modules\electron\dist" $target -Recurse
Rename-Item "$target\electron.exe" 'Gemini.exe'
New-Item "$target\resources\app" -ItemType Directory | Out-Null
Copy-Item "$PSScriptRoot\package.json", "$PSScriptRoot\main.js", "$PSScriptRoot\index.html" "$target\resources\app"
