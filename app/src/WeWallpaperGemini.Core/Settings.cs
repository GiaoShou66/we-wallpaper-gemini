// What the user wants. SettingsFile.cs keeps it in settings.json.
using System.Collections.Generic;

namespace WeWallpaperGemini.Core;

public sealed record Settings
{
    public bool On { get; init; } = true;
    public string Wallpaper { get; init; } = ""; // the project.json or the picture to show
    public bool FollowDesktop { get; init; }
    public int Opacity { get; init; } = Config.DefaultOpacity; // of the Gemini window, in percent
    public bool Sound { get; init; }
    public string Hotkey { get; init; } = Config.DefaultHotkey;
    public IReadOnlyList<string> Pictures { get; init; } = new List<string>(); // the user's own files
}
