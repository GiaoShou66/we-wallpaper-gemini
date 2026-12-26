// The window that shows the wallpaper. It lies see-through in front of Gemini, and that looks the same as a wallpaper
// behind a see-through Gemini. But Gemini itself stays solid, so the user never sees another window through it.
// Windows draws the live picture of the wallpaper window in it, in any size and at once.
// Wallpaper Engine itself needs 0.1 seconds for every new size.
using System;
using System.Drawing;
using System.Windows.Forms;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.UI.WindowsAndMessaging;
using WeWallpaperGemini.Core;

namespace WeWallpaperGemini;

internal sealed class Mirror : NativeWindow
{
    private HWND wallpaper;
    private nint picture; // what Windows draws

    // Not visible yet. It has no frame and no taskbar button, lets clicks through to Gemini and never takes the focus.
    public Mirror()
    {
        CreateHandle(new CreateParams
        {
            Caption = Config.MirrorTitle,
            Style = unchecked((int)(WINDOW_STYLE.WS_POPUP | WINDOW_STYLE.WS_DISABLED)),
            // With the last one it stays see-through where there is no picture.
            ExStyle = (int)(WINDOW_EX_STYLE.WS_EX_TOOLWINDOW | WINDOW_EX_STYLE.WS_EX_NOACTIVATE
                | WINDOW_EX_STYLE.WS_EX_LAYERED | WINDOW_EX_STYLE.WS_EX_TRANSPARENT
                | WINDOW_EX_STYLE.WS_EX_NOREDIRECTIONBITMAP)
        });
        Native.RemoveBorder(Window);
    }

    public HWND Window => (HWND)Handle;

    // How much the user sees of Gemini, in percent. Never less than the lowest opacity, so Gemini cannot disappear.
    public void SetOpacity(int percent)
    {
        byte wanted = (byte)((100 - Math.Clamp(percent, Config.LowestOpacity, 100)) * 255 / 100);
        if (Native.Alpha(Window) == wanted) return;
        PInvoke.SetLayeredWindowAttributes(Window, default, wanted, LAYERED_WINDOW_ATTRIBUTES_FLAGS.LWA_ALPHA);
    }

    // The picture before it goes away when this one is there.
    public void Show(HWND window)
    {
        nint before = 0;
        if (window != wallpaper)
        {
            before = picture;
            wallpaper = window;
            PInvoke.DwmRegisterThumbnail(Window, window, out picture);
        }
        PInvoke.GetWindowRect(Window, out RECT place);
        Fit(place.Size);
        if (before != 0) PInvoke.DwmUnregisterThumbnail(before);
    }

    // Moves only the edges. The order of the windows stays.
    public void Move(RECT place)
    {
        PInvoke.GetWindowRect(Window, out RECT now);
        // The picture before the window, so its new edge is never empty.
        bool isFirst = place.Width > now.Width || place.Height > now.Height;
        if (isFirst) Fit(place.Size);
        PInvoke.SetWindowPos(Window, default, place.X, place.Y, place.Width, place.Height,
            SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER);
        if (!isFirst) Fit(place.Size);
    }

    // Directly in front of Gemini. With "isOnTop" also in front of all normal windows.
    public void PutInFront(HWND gemini, bool isOnTop)
    {
        HWND above;
        if (isOnTop)
        {
            PutBelow(HWND.HWND_TOPMOST, default);
            above = Native.LastOnTop(gemini); // the taskbar stays above it
        }
        else
        {
            PutBelow(HWND.HWND_NOTOPMOST, default);
            above = PInvoke.GetWindow(gemini, GET_WINDOW_CMD.GW_HWNDPREV);
        }
        if (above == Window) above = PInvoke.GetWindow(Window, GET_WINDOW_CMD.GW_HWNDPREV);
        // Without a window above, null puts it in front of all normal windows.
        if (above.IsNull && Native.IsOnTop(gemini)) above = HWND.HWND_TOPMOST;
        PutBelow(above, SET_WINDOW_POS_FLAGS.SWP_SHOWWINDOW);
    }

    public void Hide()
    {
        PInvoke.ShowWindow(Window, SHOW_WINDOW_CMD.SW_HIDE);
    }

    public void Close()
    {
        PInvoke.DwmUnregisterThumbnail(picture);
        DestroyHandle();
    }

    // Only the app itself closes this window.
    protected override void WndProc(ref Message message)
    {
        if (message.Msg != PInvoke.WM_CLOSE) base.WndProc(ref message);
    }

    private void PutBelow(HWND above, SET_WINDOW_POS_FLAGS more)
    {
        PInvoke.SetWindowPos(Window, above, 0, 0, 0, 0, SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE
            | SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | more);
    }

    private void Fit(Size size)
    {
        if (size.IsEmpty || PInvoke.DwmQueryThumbnailSourceSize(picture, out SIZE full).Failed) return;
        DWM_THUMBNAIL_PROPERTIES wanted = new()
        {
            dwFlags = PInvoke.DWM_TNP_RECTSOURCE | PInvoke.DWM_TNP_RECTDESTINATION | PInvoke.DWM_TNP_VISIBLE,
            rcSource = Cover.Find(full, size),
            rcDestination = new Rectangle(Point.Empty, size),
            fVisible = true
        };
        PInvoke.DwmUpdateThumbnailProperties(picture, wanted);
    }
}
