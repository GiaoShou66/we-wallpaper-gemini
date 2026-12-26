// Names, paths and limits. No logic here.
using System;
using System.IO;

namespace WeWallpaperGemini.Core;

public static class Config
{
    public const string AppName = "WeWallpaper for Gemini";
    public const string MirrorTitle = AppName + " mirror";
    public const string PictureTitle = AppName + " picture";
    // The app's hidden window has this title, so a second copy can find the running app.
    public const string ControlTitle = AppName + " control";
    public const string OnlyOneLock = @"Local\WeWallpaperGemini";
    public const int ShowWindowMessage = 0x8001; // WM_APP + 1

    public const string GeminiProgram = "Gemini.exe";
    public const string GeminiFolder = @"\Google\Gemini\"; // somewhere in the path of the program
    public const string GeminiClass = "Chrome_WidgetWin_1";
    public const int MostGeminiWindows = 2; // each one needs extra graphics power
    public const string SnapBarClass = "XamlExplorerHostIslandWindow"; // at the top of the screen in Windows 11

    public static readonly string[] WallpaperEnginePrograms = { "wallpaper64", "wallpaper32" };
    public const string WallpaperEngineId = "431960"; // its number in Steam
    public const string WallpaperClass = "WPEOverlappedWallpaper";
    public const string WallpaperTitle = "we-wallpaper-gemini window ";
    public const string SoundMark = " with sound"; // at the end of the title when the window may be heard
    public const int Outside = 30000; // left and top of a window that is outside of all screens
    public const string WebProgram = "webwallpaper"; // shows the web wallpapers, 64 or 32 follows
    // WeWallpaper for Claude can run at the same time. Its windows end with the same mark.
    public const string ClaudeWallpaperTitle = "we-wallpaper window ";

    public const int DefaultOpacity = 85;
    public const int LowestOpacity = 40;
    public const int ThumbnailSize = 192; // the shorter side, like the next one
    public const int PictureSize = 2160;
    public const string DefaultHotkey = "Ctrl+Alt+G";

    public const string GitHubPage = "https://github.com/GiaoShou66/we-wallpaper-gemini";
    public const string ReleasesPage = GitHubPage + "/releases/latest";

    // Directly in the user's folder, so the plugin finds it easily.
    // Only the tests use another folder.
    public static string DataFolder { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".we-wallpaper-gemini");
}
