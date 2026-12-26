// Keeps one wallpaper directly behind one Gemini window. It plays in a window outside of all screens,
// and Mirror.cs shows that window behind Gemini.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;
using WeWallpaperGemini.Core;

namespace WeWallpaperGemini;

internal sealed class Backdrop
{
    private const int MostTries = 3;
    private static readonly TimeSpan longestWait = TimeSpan.FromSeconds(14); // Windows may start this app first
    private static readonly TimeSpan longestOpening = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan settling = TimeSpan.FromMilliseconds(350);
    private static readonly Wallpaper nothing = new("", "", "", "");

    public readonly HWND Gemini;
    private readonly DispatcherTimer muteTimer = new() { Interval = TimeSpan.FromSeconds(2.5) };
    private readonly Stopwatch missing = new(); // since the wallpaper should be here but is not
    private readonly Stopwatch asked = new(); // since the last try to open it
    private Wallpaper wallpaper = nothing;
    private bool sound;
    private int tries;
    private int mutesLeft;
    private string title = ""; // of the window that Wallpaper Engine opens
    private HWND old; // the window of the wallpaper before this one
    private bool isDrawn; // a new window is black for some moments
    private readonly Mirror mirror = new(); // the window that the user sees
    private readonly DispatcherTimer everyPicture = new(); // runs only while the scale changes
    private double scale = 1; // how large Windows draws Gemini
    private double oldScale = 1;
    private double newScale = 1;
    private long changed; // when Windows began to change it
    private Point held; // the point of Gemini that the mouse holds
    private long released; // when the user let go of Gemini
    private bool isAnimated = true;
    private bool? round;

    public Backdrop(HWND gemini)
    {
        Gemini = gemini;
        muteTimer.Tick += (sender, tick) => Mute();
        everyPicture.Tick += (sender, tick) =>
        {
            everyPicture.Stop();
            PInvoke.DwmFlush(); // waits for the next picture on the screen
            Sync(); // starts it again
        };
    }

    public event Action<string>? ProblemFound;

    // Set at the end of the app, so an event that is still on its way does not bring a wallpaper back.
    public static bool IsOver { get; set; }

    // Where the wallpaper plays. Null while there is no such window.
    public HWND Window { get; private set; }

    public bool IsMissing => missing.IsRunning;

    public int Opacity { get; set; } = 100;

    // Where the mouse holds Gemini. Null while the user does not drag it.
    public Grip? Grip
    {
        get;
        set
        {
            field = value;
            if (value == null) released = Stopwatch.GetTimestamp();
        }
    }

    // The user let go of Gemini, but Windows still takes away what it showed behind it.
    private bool IsSettling => Grip == null && Stopwatch.GetElapsedTime(released) < settling;

    // The old wallpaper stays until the new one can be seen.
    public void Show(Wallpaper wanted, bool withSound)
    {
        if (wanted == wallpaper && withSound == sound) return;
        wallpaper = wanted;
        sound = withSound;
        tries = 0;
        missing.Restart();
        Open();
    }

    public void Close()
    {
        GeminiWindows.SetOpacity(Gemini, 100);
        SetAnimation(true);
        mirror.Close();
        CloseWindow(Window);
        CloseWindow(old);
        Window = HWND.Null;
        old = HWND.Null;
        wallpaper = nothing;
        title = "";
        missing.Reset();
        muteTimer.Stop();
    }

    // Takes the window that Wallpaper Engine opened for this. False when it is for something else.
    public bool Take(HWND window)
    {
        if (window == Window) return true;
        if (Native.Title(window) != title) return false;
        RemoveFrame(window);
        Use(window);
        if (!sound && wallpaper.Type != "web") // WebSound mutes the web pages
        {
            mutesLeft = 3;
            Mute();
            muteTimer.Start();
        }
        return true;
    }

    // Somebody else closed the wallpaper window, or Wallpaper Engine stopped.
    public void Lose()
    {
        if (!IsOver) Log.Write("The wallpaper window closed, but not because of this app.");
        GeminiWindows.SetOpacity(Gemini, 100);
        SetAnimation(true);
        mirror.Hide();
        Window = HWND.Null;
        if (IsMissing) return; // the next one is already on its way
        if (asked.Elapsed > TimeSpan.FromMinutes(1)) tries = 0; // it did work for a while
        asked.Reset();
        missing.Restart();
    }

    // Runs every few seconds while the wallpaper is missing.
    public void CheckMissing()
    {
        if (!IsMissing) return;
        if (!asked.IsRunning)
        {
            Open(); // maybe Wallpaper Engine is running now
            if (!asked.IsRunning && missing.Elapsed > longestWait) ProblemFound?.Invoke(Texts.Get("problemStopped"));
        }
        else if (asked.Elapsed > longestOpening)
        {
            if (tries < MostTries) Open();
            else GiveUp();
        }
    }

    // Runs after every event of the Gemini window, so it changes only what is wrong.
    // It does not wait for Wallpaper Engine, so the app keeps working when Wallpaper Engine hangs.
    // False when another window was between Gemini and its wallpaper.
    public bool Sync()
    {
        if (Window.IsNull || IsOver) return true;
        if (!PInvoke.IsWindowVisible(Gemini) || PInvoke.IsIconic(Gemini) || Native.IsCloaked(Gemini))
        {
            mirror.Hide();
            if (PInvoke.IsWindowVisible(Window)) PInvoke.ShowWindowAsync(Window, SHOW_WINDOW_CMD.SW_HIDE);
            CloseOld();
            return true;
        }
        PlaceWindow();
        UpdateScale();
        if (scale != newScale || IsSettling) everyPicture.Start();
        bool isReady = isDrawn && PInvoke.IsWindowVisible(Window);
        if (isReady) ChooseSide();
        bool isNext = IsNext();
        RECT gemini = Native.FrameBounds(Gemini);
        // Not while it is small, because a drop there gives Gemini a new size before its drag ends.
        if (Grip != null && scale == 1) held = Grip.Find(gemini, Cursor.Position);
        RECT place = Shrink.Place(gemini, held, scale);
        if (!isNext || !IsAt(mirror.Window, place)) mirror.Place(Gemini, place, isNext);
        SetCorners(scale == 1 && Native.HasRoundCorners(Gemini));
        // Until then Gemini stays at 100%, or keeps the wallpaper before this one.
        if (!isReady) return isNext;
        mirror.Show(Window);
        SetAnimation(false);
        if (mirror.IsInFront) GeminiWindows.SetOpacity(Gemini, 100);
        else GeminiWindows.SetOpacity(Gemini, Opacity);
        CloseOld();
        return isNext;
    }

    // Puts every Gemini window back to normal and closes every wallpaper window, also those of a killed app.
    public static void RemoveAll()
    {
        foreach (HWND window in GeminiWindows.Find())
        {
            GeminiWindows.SetOpacity(window, 100);
            Native.Animate(window, true);
        }
        foreach (HWND window in WallpaperEngine.FindWindows()) CloseWindow(window);
        WebSound.Wait();
    }

    public static void CloseWindow(HWND window)
    {
        if (window.IsNull) return;
        PInvoke.ShowWindowAsync(window, SHOW_WINDOW_CMD.SW_HIDE); // a web wallpaper needs some seconds to close
        if (WebSound.IsOurs) WebSound.Close(window); // and takes the mute back
        else PInvoke.PostMessage(window, PInvoke.WM_CLOSE, default, default);
    }

    private void Open()
    {
        if (IsOver) return;
        muteTimer.Stop(); // it belongs to the window before
        title = Config.WallpaperTitle + Guid.NewGuid();
        if (sound) title += Config.SoundMark;
        if (wallpaper.IsPicture)
        {
            OpenPicture(wallpaper);
        }
        else if (!WallpaperEngine.Open(title, wallpaper.File, MonitorSize()))
        {
            asked.Reset(); // it is not running, so CheckMissing tries again
            return;
        }
        tries++;
        asked.Restart();
    }

    private async void OpenPicture(Wallpaper wanted)
    {
        BitmapSource? picture = await Task.Run(() => PictureFile.Load(wanted.File, Config.PictureSize));
        if (wanted != wallpaper) return; // the user chose something else meanwhile
        if (picture == null) GiveUp();
        else Use(PictureWindow.Open(picture));
    }

    private async void Use(HWND window)
    {
        CloseOld();
        old = Window;
        Window = window;
        missing.Reset();
        isDrawn = false;
        Sync();
        await Task.Delay(250);
        if (window != Window) return; // there is a newer one
        isDrawn = true;
        Sync();
    }

    private void GiveUp()
    {
        missing.Reset();
        ProblemFound?.Invoke(Texts.Get("problemOpen", wallpaper.Title));
    }

    private void CloseOld()
    {
        CloseWindow(old);
        old = HWND.Null;
    }

    private Size MonitorSize()
    {
        return Screen.FromHandle(Gemini).Bounds.Size;
    }

    // Wallpaper Engine draws in the size of the monitor and not of Gemini, because every new size takes it 0.1 seconds.
    private void PlaceWindow()
    {
        PInvoke.GetWindowRect(Window, out RECT now);
        Size size = now.Size;
        if (WallpaperEngine.IsOurWindow(Window)) size = MonitorSize(); // a picture keeps its own
        RECT place = new(new Point(Config.Outside, Config.Outside), size);
        if (now.Equals(place) && PInvoke.IsWindowVisible(Window)) return;
        PInvoke.SetWindowPos(Window, default, place.X, place.Y, place.Width, place.Height,
            SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE
            | SET_WINDOW_POS_FLAGS.SWP_SHOWWINDOW | SET_WINDOW_POS_FLAGS.SWP_ASYNCWINDOWPOS);
    }

    // Windows 11 draws Gemini small while the user holds it over the bar at the top of the screen.
    // No function tells that, but only then the bar is directly below Gemini.
    private void UpdateScale()
    {
        HWND below = Native.NextVisible(Gemini);
        while (Native.ProcessId(below) == Environment.ProcessId) below = Native.NextVisible(below); // the wallpaper
        double wanted = 1;
        if (Grip != null && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) && Native.ClassName(below) == Config.SnapBarClass)
        {
            PInvoke.GetWindowRect(Gemini, out RECT whole);
            wanted = Shrink.SmallWidth * PInvoke.GetDpiForWindow(Gemini) / 96.0 / whole.Width;
        }
        if (wanted != newScale)
        {
            oldScale = scale;
            newScale = wanted;
            changed = Stopwatch.GetTimestamp();
        }
        scale = Shrink.Scale(oldScale, newScale, Stopwatch.GetElapsedTime(changed));
    }

    // Windows needs 0.3 seconds to make a window as large as the screen or a side of it. It shows an old picture of Gemini
    // meanwhile, larger or smaller than the wallpaper and maybe solid. Without that animation both are there at once.
    private void SetAnimation(bool wanted)
    {
        if (isAnimated == wanted) return;
        isAnimated = wanted;
        Native.Animate(Gemini, wanted);
    }

    // While the user drags Gemini, Windows draws its own things directly behind it: the bar at the top of the screen
    // and a preview made of glass. So the wallpaper goes in front of Gemini then, as see-through as Gemini was solid.
    // That gives the same colors.
    private void ChooseSide()
    {
        int wanted = 100;
        if (Grip != null || IsSettling || scale != 1) wanted -= Math.Max(Opacity, Config.LowestOpacity);
        if (wanted == mirror.Opacity) return;
        PInvoke.DwmFlush(); // so the changes of both windows come with the same picture on the screen
        // Before the wallpaper goes behind it, so the user never sees Gemini without the wallpaper.
        if (wanted == 100) GeminiWindows.SetOpacity(Gemini, Opacity);
        mirror.Opacity = wanted;
    }

    // Is nothing between Gemini and the wallpaper?
    private bool IsNext()
    {
        if (mirror.IsInFront) return Native.NextVisible(mirror.Window) == Gemini;
        return Native.NextVisible(Gemini) == mirror.Window;
    }

    private static bool IsAt(HWND window, RECT place)
    {
        PInvoke.GetWindowRect(window, out RECT now);
        return now.Equals(place);
    }

    private void SetCorners(bool wanted)
    {
        if (round == wanted) return;
        round = wanted;
        Native.SetRoundCorners(mirror.Window, wanted);
    }

    // No frame and no taskbar button. It ignores clicks and never takes the focus.
    private static void RemoveFrame(HWND window)
    {
        WINDOW_EX_STYLE style = Native.ExtendedStyle(window);
        style |= WINDOW_EX_STYLE.WS_EX_TOOLWINDOW | WINDOW_EX_STYLE.WS_EX_NOACTIVATE;
        style &= ~WINDOW_EX_STYLE.WS_EX_APPWINDOW;
        // The taskbar notices the change only when the window is shown again.
        PInvoke.ShowWindow(window, SHOW_WINDOW_CMD.SW_HIDE);
        Native.SetStyle(window, WINDOW_STYLE.WS_POPUP | WINDOW_STYLE.WS_CLIPSIBLINGS | WINDOW_STYLE.WS_DISABLED);
        Native.SetExtendedStyle(window, style);
        PInvoke.SetWindowPos(window, default, 0, 0, 0, 0,
            SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER
            | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED);
    }

    // A wallpaper that is still loading can miss this, so it is sent three times.
    private void Mute()
    {
        WallpaperEngine.Mute(title);
        mutesLeft--;
        if (mutesLeft == 0) muteTimer.Stop();
    }
}
