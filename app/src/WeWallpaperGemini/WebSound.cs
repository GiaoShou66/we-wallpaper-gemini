// Wallpaper Engine has no volume for web pages, so this mutes them in the volume mixer of Windows.
// Windows gives the mute also to the web pages that start later, for example on the desktop.
// So it is taken back when the wallpaper closes, and a page that got it only this way is unmuted.
// WeWallpaper for Claude does the same with its own pages. When both apps run, they must not undo each other.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using WeWallpaperGemini.Core;

namespace WeWallpaperGemini;

internal static class WebSound
{
    private const int LongestEnd = 3000;
    private static readonly int[] checksAfterMute = { 30, 100, 500 }; // milliseconds between them
    private static readonly object turn = new(); // the mixer reports on many threads
    private static VolumeMixer? mixer;
    private static Task closing = Task.CompletedTask;

    // False when the user did the mute. It is a file, so it is still known after a crash.
    // shortcut: when the user mutes a web page of the desktop while ours is muted, that mute can get lost.
    // Windows keeps one mute for all web pages. Change it when somebody misses it.
    public static bool IsOurs
    {
        get
        {
            return File.Exists(Mark);
        }
        private set
        {
            if (value) File.WriteAllText(Mark, "");
            else File.Delete(Mark);
        }
    }

    private static string Mark => Path.Combine(Config.DataFolder, "web-sound-muted");

    public static void Start()
    {
        VolumeMixer.Run(() => mixer = new VolumeMixer(Check));
    }

    // Closes a wallpaper window and takes the mute back.
    public static void Close(HWND window)
    {
        closing = Task.WhenAll(closing, VolumeMixer.Run(() => CloseAndUnmute(window)));
    }

    public static void Wait()
    {
        closing.Wait(LongestEnd);
    }

    // Is it the sound of the web page in this window? One program shows the page, and a child of it plays the sound.
    public static bool IsFrom(MixerLine line, HWND window)
    {
        uint page = WallpaperEngine.PageProcess(window);
        return page != 0 && page == Native.ParentProcess(line.ProcessId);
    }

    // The first sound comes about 70 ms after this report, so nothing is heard.
    private static void Check(MixerLine line)
    {
        if (!IsWebPage(line)) return;
        lock (turn)
        {
            if (!IsSilent(line, WallpaperEngine.FindWindows()))
            {
                if (IsOurs) TakeBack(line);
                return;
            }
            if (!line.IsMuted) Mute(line); // else maybe the user did it
        }
        KeepMuted(line);
    }

    private static void Mute(MixerLine line)
    {
        line.IsMuted = true;
        IsOurs = true;
    }

    // WeWallpaper for Claude does not know this page. It can take the mute away at the same moment.
    private static void KeepMuted(MixerLine line)
    {
        foreach (int wait in checksAfterMute)
        {
            Thread.Sleep(wait);
            lock (turn)
            {
                if (!line.IsMuted && IsSilent(line, WallpaperEngine.FindWindows())) Mute(line);
            }
        }
    }

    // Not from a page that WeWallpaper for Claude keeps silent.
    private static void TakeBack(MixerLine line)
    {
        if (IsSilent(line, WallpaperEngine.FindClaudeWindows())) return;
        line.IsMuted = false;
        ForgetMute();
    }

    // Windows forgets the mute only when it ends after the sound and before the program. That is about 50 ms.
    private static void CloseAndUnmute(HWND window)
    {
        List<MixerLine> lines = new();
        try
        {
            lines = VolumeMixer.FindLines().FindAll(line => line.IsMuted && IsFrom(line, window));
        }
        finally
        {
            PInvoke.PostMessage(window, PInvoke.WM_CLOSE, default, default);
        }
        Stopwatch time = Stopwatch.StartNew();
        foreach (MixerLine line in lines)
        {
            while (line.State == AudioSessionState.AudioSessionStateActive && time.ElapsedMilliseconds < LongestEnd)
            {
                Thread.Sleep(5);
            }
            if (line.State == AudioSessionState.AudioSessionStateInactive) line.IsMuted = false;
            if (line.State != AudioSessionState.AudioSessionStateInactive) return; // the next web page gets unmuted
        }
        lock (turn)
        {
            if (lines.Count > 0) ForgetMute();
        }
    }

    private static void ForgetMute()
    {
        if (!VolumeMixer.FindLines().Exists(line => line.IsMuted && IsWebPage(line))) IsOurs = false;
    }

    private static bool IsWebPage(MixerLine line)
    {
        string program = Path.GetFileName(Native.ProgramPath(line.ProcessId));
        return program.StartsWith(Config.WebProgram, StringComparison.OrdinalIgnoreCase);
    }

    // Is it from one of these wallpaper windows, and must that window not be heard?
    private static bool IsSilent(MixerLine line, List<HWND> windows)
    {
        return windows.Exists(window => IsFrom(line, window) && !WallpaperEngine.MayBeHeard(window));
    }
}
