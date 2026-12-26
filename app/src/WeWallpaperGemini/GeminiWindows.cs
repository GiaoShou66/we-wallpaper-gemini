// Finds the windows of the Gemini app.
// The small chats that open with Alt+Space and Alt+G have no frame, so they stay as they are.
using System;
using System.Collections.Generic;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;
using WeWallpaperGemini.Core;

namespace WeWallpaperGemini;

internal static class GeminiWindows
{
    // Set by --only-pid. The window test uses it, so it never touches the real Gemini window.
    public static uint OnlyProcess;

    // Hidden windows too, because Gemini can hide its window and show it again.
    public static List<HWND> Find()
    {
        return Native.FindWindows(IsGemini);
    }

    public static bool IsGemini(HWND window)
    {
        if (Native.ClassName(window) != Config.GeminiClass) return false;
        if (!PInvoke.GetWindow(window, GET_WINDOW_CMD.GW_OWNER).IsNull) return false;
        if (!Native.Style(window).HasFlag(WINDOW_STYLE.WS_CAPTION | WINDOW_STYLE.WS_THICKFRAME)) return false;

        uint processId = Native.ProcessId(window);
        if (OnlyProcess != 0 && processId != OnlyProcess) return false;
        return GeminiPath.IsGemini(Native.ProgramPath(processId));
    }

    // Version 0.1.0 made Gemini itself see-through, and it stayed like that when the app was killed.
    public static void MakeSolid(HWND window)
    {
        if (Native.Alpha(window) < 0) return; // it has no opacity of its own
        PInvoke.SetLayeredWindowAttributes(window, default, 255, LAYERED_WINDOW_ATTRIBUTES_FLAGS.LWA_ALPHA);
    }
}
