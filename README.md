# WeWallpaper for Gemini

**Unofficial. Not made or endorsed by Google or Wallpaper Engine.**

Live wallpapers behind the Gemini app on Windows 11. [繁體中文](README.zh-TW.md)

WeWallpaper for Gemini keeps a Wallpaper Engine wallpaper (scene, video or web) or your own picture directly behind the Gemini window, and makes that window partly see-through. It does not change any file or code of Gemini or Wallpaper Engine.

![A demo window with a wallpaper behind it](docs/behind.png)

*A demo window in place of Gemini, at 65% opacity.*

![The library with some pictures](docs/library.png)

![The settings](docs/settings.png)

## You need

- Windows 11 on a 64-bit PC, and the [Gemini app for Windows](https://gemini.google/desktop)
- [Wallpaper Engine](https://www.wallpaperengine.io) for live wallpapers. Without it you can use your own jpg and png pictures.

## Install

1. Download `WeWallpaperGemini-Setup-<version>.exe` from [Releases](https://github.com/GiaoShou66/we-wallpaper-gemini/releases/latest).
2. Start it. It needs no admin rights and installs to `%LOCALAPPDATA%\Programs\WeWallpaperGemini`.
3. Follow the three steps in the window that opens.

You can use it together with [WeWallpaper for Claude](https://github.com/GiaoShou66/we-wallpaper). Each app has its own settings, hotkey and wallpapers.

### Windows may warn you

The installer has no code signature yet, so Windows does not know it and can show "Windows protected your PC". Before you go on, check that GitHub built the file from this source code. With [GitHub CLI](https://cli.github.com):

```powershell
gh attestation verify .\WeWallpaperGemini-Setup-<version>.exe --repo GiaoShou66/we-wallpaper-gemini
```

If the check passes, "More info" and "Run anyway" start the installer. If it fails, delete the file.

Smart App Control can block the app completely. Then please wait for a signed version, and leave Smart App Control and Defender on.

## The plugin

The app works without it. The plugin adds the command `/wallpaper` to Antigravity, the Antigravity CLI (`agy`) and Gemini CLI. It needs [Node.js](https://nodejs.org) 20 or newer.

For Antigravity and `agy`:

```powershell
agy plugin install https://github.com/GiaoShou66/we-wallpaper-gemini/tree/main/plugin
```

For Gemini CLI:

```powershell
gemini extensions install https://github.com/GiaoShou66/we-wallpaper-gemini
```

Then start a new session and type `/wallpaper next`, or just say "next wallpaper behind Gemini". [All commands](plugin/README.md#use)

Google does not let other people make plugins for the Gemini app itself yet. There, use the hotkey or the tray icon.

## Use

- **Library:** click a wallpaper, then Apply. "Add a picture…" adds your own pictures.
- **Settings:** opacity from 40 to 100%, sound, follow my desktop, hotkey, start with Windows.
- **Status:** what runs, the last error, and "Reset Gemini window" when something looks wrong.
- **Ctrl+Alt+G** turns the wallpaper on or off.
- Closing the window keeps the app in the tray. Exit in the tray menu stops it and sets Gemini back to 100%.

If the wallpaper freezes when Gemini is maximized: in Wallpaper Engine, open Settings > Performance and set "Other application maximized" to "Keep running".

## Update

- **App:** download and start the new installer. It closes the running app, replaces it and starts it again. Your settings stay. The app never goes online, so "Check for updates" only opens the Releases page in your browser.
- **Plugin:** run the `agy plugin install` command again. For Gemini CLI: `gemini extensions update we-wallpaper-gemini`

## Uninstall

- **App:** Windows Settings > Apps > Installed apps > WeWallpaper for Gemini > Uninstall. This sets Gemini back to 100%, stops the app and removes its startup entry. It asks if it should delete your settings too.
- **Plugin:** `agy plugin uninstall we-wallpaper-gemini` or `gemini extensions uninstall we-wallpaper-gemini`

If Gemini stays see-through after the app was killed, start the app again. It repairs the window when it starts.

## Limits

- Windows fades the whole Gemini window, so the text fades too. A higher opacity helps, and so does the dark theme: in Gemini, open Settings > Theme and select Dark.
- The small chats that open with Alt+Space and Alt+G have no wallpaper.
- Wallpaper Engine must be running to show its wallpapers. Application wallpapers do not work.
- When sound is off, web wallpapers are muted in the volume mixer of Windows. A web wallpaper that starts on your desktop at the same time is muted too, until the one behind Gemini closes.
- Made for the Gemini app 1.29. If an update of Gemini breaks something, please open an [issue](https://github.com/GiaoShou66/we-wallpaper-gemini/issues).

## What it touches

- **Gemini:** only the opacity of its window, with a normal Windows function. No injected code, no changed files, no debugging port. It does not read your chats.
- **Files:** settings, status, log and small previews in `%USERPROFILE%\.we-wallpaper-gemini`.
- **Network:** nothing. No telemetry.
- **What the agent sees:** when you use the plugin, the names of your wallpapers become part of the chat. File paths do not.

## Build it yourself

You need the .NET 10 SDK, Node.js and [Inno Setup 6](https://jrsoftware.org/isinfo.php).

```powershell
dotnet build app/WeWallpaperGemini.slnx -c Release
dotnet run --project app/tests/WeWallpaperGemini.Tests -c Release
node --test tests/plugin.test.js
agy plugin validate --strict plugin
```

- `app/installer/WeWallpaperGemini.iss` shows how to make the installer.
- `app/tests/WindowTest` runs the real app on stand-in windows. It moves the mouse, so do not touch the PC for a minute. GitHub runs it for every change, see [ci.yml](.github/workflows/ci.yml).

## Credits

The app is made from [WeWallpaper for Claude](https://github.com/GiaoShou66/we-wallpaper). These projects showed how to keep a wallpaper behind the window of an AI app. All of them use the MIT License, and the app shows their notices under About > Licenses:

- [ClaudeWEBg](https://github.com/GenjiM1n4moto/ClaudeWEBg), (c) 2026 NQK923 and ClaudeWEBg contributors
- [live-backdrop](https://github.com/marcossimo/live-backdrop), (c) 2026 marcossimo and Live Backdrop contributors
- [Claude-Wallpaper](https://github.com/Youzi0821/Claude-Wallpaper), (c) 2026 Youzi0821

## License

[MIT](LICENSE)
