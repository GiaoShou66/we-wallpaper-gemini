# WeWallpaper for Gemini: the plugin

Controls [WeWallpaper for Gemini](https://github.com/GiaoShou66/we-wallpaper-gemini) from Antigravity, the Antigravity CLI and Gemini CLI: a live wallpaper behind the window of the Gemini app on Windows.

Unofficial. Not made or endorsed by Google or Wallpaper Engine.

## You need

- The Windows app from [Releases](https://github.com/GiaoShou66/we-wallpaper-gemini/releases/latest). This plugin does not download or install it.
- [Node.js](https://nodejs.org) 20 or newer

## Install

In Antigravity and the Antigravity CLI:

```
agy plugin install https://github.com/GiaoShou66/we-wallpaper-gemini/tree/main/plugin
```

In Gemini CLI:

```
gemini extensions install https://github.com/GiaoShou66/we-wallpaper-gemini
```

Then start a new session.

## Use

| Command | What it does |
| --- | --- |
| `/wallpaper` | Shows what is on now, and your wallpapers |
| `/wallpaper on` or `off` | Shows or hides the wallpaper |
| `/wallpaper next` | Goes to the next wallpaper in the library |
| `/wallpaper set <name>` | Shows the wallpaper with this name. A part of the name is enough |
| `/wallpaper opacity <40-100>` | Makes Gemini more or less see-through |

You can also just say "next wallpaper behind Gemini".

## What it touches

- Writes `settings.json` in `%USERPROFILE%\.we-wallpaper-gemini`, and only reads the other files there.
- Starts no other programs.
- No network and no telemetry.
- The agent sees the names of your wallpapers, but no file paths.

## License

MIT
