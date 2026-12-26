// Gives the Gemini windows their wallpaper. Windows reports every change as an event, so nothing polls.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using Microsoft.Win32;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Accessibility;
using Windows.Win32.UI.WindowsAndMessaging;
using WeWallpaperGemini.Core;

namespace WeWallpaperGemini;

internal sealed class Engine
{
    private const int MostCorrections = 20; // of the order in one second

    private readonly WINEVENTPROC onEvent; // kept here, so it is not collected while Windows calls it
    private readonly List<Backdrop> backdrops = new();
    private readonly Dictionary<uint, HWINEVENTHOOK> moveHooks = new(); // one for each Gemini program
    // Once more after the last event, because Gemini and Wallpaper Engine can change their windows a little later.
    private readonly DispatcherTimer lateCheck = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly DispatcherTimer orderCheck = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer missingCheck = new() { Interval = TimeSpan.FromSeconds(5) };
    private Wallpaper? wallpaper; // null while it is turned off
    private int opacity = 100;
    private bool sound;
    private int corrections; // since orderCheck started
    private string lastProblem = "";

    public Engine()
    {
        onEvent = OnEvent;
        Listen(PInvoke.EVENT_SYSTEM_FOREGROUND, PInvoke.EVENT_SYSTEM_FOREGROUND, 0);
        Listen(PInvoke.EVENT_SYSTEM_MOVESIZESTART, PInvoke.EVENT_SYSTEM_MOVESIZEEND, 0);
        Listen(PInvoke.EVENT_OBJECT_DESTROY, PInvoke.EVENT_OBJECT_REORDER, 0); // also show and hide
        Listen(PInvoke.EVENT_OBJECT_CLOAKED, PInvoke.EVENT_OBJECT_UNCLOAKED, 0);
        lateCheck.Tick += (sender, tick) => { lateCheck.Stop(); Sync(); };
        orderCheck.Tick += (sender, tick) => { orderCheck.Stop(); corrections = 0; CheckOrder(); };
        missingCheck.Tick += (sender, tick) => CheckMissing();
        SystemEvents.DisplaySettingsChanged += (sender, change) => RunSafely(SyncTwice);
        SystemEvents.SessionEnding += (sender, end) => Backdrop.RemoveAll();
    }

    public event Action<string>? ProblemFound;

    // Null turns the wallpaper off.
    public void Apply(Wallpaper? wanted, int percent, bool withSound)
    {
        if (wanted != wallpaper) lastProblem = "";
        wallpaper = wanted;
        opacity = percent;
        sound = withSound;
        Refresh();
    }

    // For the Status page: every visible Gemini window and its wallpaper.
    public List<StatusLine> Describe()
    {
        List<StatusLine> lines = new();
        foreach (HWND gemini in FindVisible())
        {
            RECT place = Native.FrameBounds(gemini);
            Backdrop? backdrop = backdrops.Find(one => one.Gemini == gemini);
            bool hasWallpaper = backdrop != null && !backdrop.Window.IsNull;
            lines.Add(new StatusLine(hasWallpaper, "Gemini, " + place.Width + " × " + place.Height, DescribeOne(backdrop)));
        }
        return lines;
    }

    // Windows and SystemEvents can hide an error in an event, and then the app would run on.
    public static void RunSafely(Action work)
    {
        try
        {
            work();
        }
        catch (Exception error)
        {
            Program.StopAfter(error);
        }
    }

    private string DescribeOne(Backdrop? backdrop)
    {
        if (wallpaper == null) return Texts.Get("off");
        if (backdrop == null) return Texts.Get("notShown", Config.MostGeminiWindows);
        if (!backdrop.Window.IsNull) return Texts.Get("shown", opacity);
        if (backdrop.IsMissing) return Texts.Get("opening");
        return Texts.Get("failed");
    }

    private static List<HWND> FindVisible()
    {
        return GeminiWindows.Find().FindAll(window => PInvoke.IsWindowVisible(window));
    }

    // Gives the visible Gemini windows a wallpaper, up to the limit. All others lose theirs.
    private void Refresh()
    {
        List<HWND> visible = FindVisible();
        foreach (Backdrop backdrop in backdrops.ToArray())
        {
            if (wallpaper != null && visible.Contains(backdrop.Gemini)) continue;
            backdrops.Remove(backdrop);
            backdrop.Close();
        }
        foreach (HWND gemini in visible)
        {
            if (wallpaper == null || backdrops.Count >= Config.MostGeminiWindows) break;
            if (backdrops.Exists(one => one.Gemini == gemini)) continue;
            Backdrop backdrop = new(gemini);
            backdrop.ProblemFound += Report;
            backdrops.Add(backdrop);
        }
        ListenToMoves();
        if (wallpaper == null) return;

        foreach (Backdrop backdrop in backdrops)
        {
            // Only one of them plays sound, because two at the same time make an echo.
            bool playsSound = sound && !wallpaper.IsPicture && backdrop == backdrops[0];
            backdrop.Opacity = opacity;
            backdrop.Show(wallpaper, playsSound);
        }
        Sync();
        if (backdrops.Exists(one => one.IsMissing)) missingCheck.Start();
    }

    // False when a wallpaper was not directly in front of its Gemini window.
    private bool Sync()
    {
        bool isRight = true;
        foreach (Backdrop backdrop in backdrops)
        {
            if (!backdrop.Sync()) isRight = false;
        }
        return isRight;
    }

    // Runs at once after every change, or the user sees Gemini without its wallpaper. Every correction changes the order
    // again. When another program wants the same place, that could go on without end, so there is a limit.
    private void CheckOrder()
    {
        if (corrections >= MostCorrections) return; // the timer checks it again
        if (Sync()) return;
        corrections++;
        orderCheck.Start();
    }

    private void SyncTwice()
    {
        Sync();
        lateCheck.Stop(); // starts the time again
        lateCheck.Start();
    }

    private void CheckMissing()
    {
        foreach (Backdrop backdrop in backdrops) backdrop.CheckMissing();
        if (!backdrops.Exists(one => one.IsMissing)) missingCheck.Stop();
    }

    private void Report(string problem)
    {
        if (problem == lastProblem) return;
        lastProblem = problem;
        ProblemFound?.Invoke(problem);
    }

    private HWINEVENTHOOK Listen(uint first, uint last, uint processId)
    {
        return PInvoke.SetWinEventHook(first, last, HMODULE.Null, onEvent, processId, 0, PInvoke.WINEVENT_SKIPOWNPROCESS);
    }

    // Only for the programs of these Gemini windows, because every move of the mouse is such an event too.
    private void ListenToMoves()
    {
        HashSet<uint> wanted = backdrops.Select(one => Native.ProcessId(one.Gemini)).ToHashSet();
        foreach (uint process in moveHooks.Keys.Except(wanted).ToArray())
        {
            PInvoke.UnhookWinEvent(moveHooks[process]);
            moveHooks.Remove(process);
        }
        foreach (uint process in wanted.Except(moveHooks.Keys).ToArray())
        {
            moveHooks[process] = Listen(PInvoke.EVENT_OBJECT_LOCATIONCHANGE, PInvoke.EVENT_OBJECT_LOCATIONCHANGE, process);
        }
    }

    private void OnEvent(HWINEVENTHOOK hook, uint change, HWND window, int objectId, int childId, uint thread, uint time)
    {
        if (change == PInvoke.EVENT_OBJECT_REORDER)
        {
            // The desktop holds all windows, so one of them went up or down, maybe Gemini in front of its wallpaper.
            if (window != PInvoke.GetDesktopWindow()) return;
            if (backdrops.Exists(one => one.Grip != null)) RunSafely(() => Sync()); // Gemini can be small now
            else RunSafely(CheckOrder);
            return;
        }
        if (objectId != 0 || childId != 0) return; // not the window itself, but the caret or a control in it
        RunSafely(() => Handle(change, window));
    }

    private void Handle(uint change, HWND window)
    {
        if (change == PInvoke.EVENT_SYSTEM_FOREGROUND)
        {
            SyncTwice();
        }
        else if (change == PInvoke.EVENT_OBJECT_SHOW && WallpaperEngine.IsOurWindow(window))
        {
            WallpaperEngine.HasOpened(Native.Title(window));
            // Nobody waits for it when the user turned it off or chose another wallpaper meanwhile.
            if (!backdrops.Exists(one => one.Take(window))) Backdrop.CloseWindow(window);
            SyncTwice();
        }
        else if (backdrops.Find(one => one.Gemini == window) is Backdrop backdrop)
        {
            if (change == PInvoke.EVENT_SYSTEM_MOVESIZESTART) backdrop.Grip = new Grip();
            if (change == PInvoke.EVENT_SYSTEM_MOVESIZEEND) backdrop.Grip = null;
            if (change == PInvoke.EVENT_OBJECT_HIDE || change == PInvoke.EVENT_OBJECT_DESTROY) Refresh();
            else SyncTwice();
        }
        else if (change == PInvoke.EVENT_OBJECT_SHOW)
        {
            if (GeminiWindows.IsGemini(window)) Refresh();
            else if (!Native.Style(window).HasFlag(WINDOW_STYLE.WS_CHILD)) CheckOrder(); // it can be between Gemini and its wallpaper
        }
        else if (change == PInvoke.EVENT_OBJECT_DESTROY)
        {
            Backdrop? loser = backdrops.Find(one => one.Window == window);
            if (loser == null) return;
            loser.Lose();
            missingCheck.Start();
        }
    }
}
