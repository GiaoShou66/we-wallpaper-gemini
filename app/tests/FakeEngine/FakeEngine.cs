// Knows only the commands of Wallpaper Engine that the app uses. Its window has the same class and title as a real one.
// wallpaper64.exe                                             runs until somebody stops it
// wallpaper64.exe -control openWallpaper -file ... -playInWindow ...   shows moving stripes in a window
// All other commands do nothing.
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class FakeEngine
{
    private const string ClassName = "WPEOverlappedWallpaper";
    private const uint WithoutFrame = 0x80000000;
    private const uint WithOpacity = 0x00080000;
    private const uint WM_DESTROY = 0x0002;
    private const int WithoutFocus = 4; // Wallpaper Engine does not take it either
    private const int Stripe = 80;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WindowClass
    {
        public uint Style;
        public WindowProcedure Procedure;
        public int ClassExtra;
        public int WindowExtra;
        public nint Instance;
        public nint Icon;
        public nint Cursor;
        public nint Background;
        public string? MenuName;
        public string Name;
    }

    private delegate nint WindowProcedure(nint window, uint message, nint first, nint second);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClass(ref WindowClass definition);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowEx(uint extended, string className, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint DefWindowProc(nint window, uint message, nint first, nint second);
    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint window, int how);
    [DllImport("user32.dll")]
    private static extern bool SetLayeredWindowAttributes(nint window, uint color, byte opacity, uint flags);

    private static readonly WindowProcedure procedure = OnMessage; // kept here, so it is not collected while Windows calls it
    private static int step;

    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        string command = Find(args, "-control");
        if (command == "") Thread.Sleep(Timeout.Infinite);
        if (command == "openWallpaper") Open(args);
    }

    private static void Open(string[] args)
    {
        Thread.Sleep(200); // Wallpaper Engine is not faster
        WindowClass definition = new();
        definition.Procedure = procedure;
        definition.Name = ClassName;
        RegisterClass(ref definition);
        // Windows cuts off what a normal window draws outside of the screens, but not in a window with an opacity.
        // Wallpaper Engine draws with the graphics card, so it does not need that.
        nint window = CreateWindowEx(WithOpacity, ClassName, Find(args, "-playInWindow"), WithoutFrame,
            int.Parse(Find(args, "-x")), int.Parse(Find(args, "-y")),
            int.Parse(Find(args, "-width")), int.Parse(Find(args, "-height")), 0, 0, 0, 0);
        SetLayeredWindowAttributes(window, 0, 255, 2); // solid
        ShowWindow(window, WithoutFocus);
        using System.Windows.Forms.Timer timer = new() { Interval = 30 };
        timer.Tick += (sender, tick) => Draw(window);
        timer.Start();
        Application.Run();
    }

    private static void Draw(nint window)
    {
        step = (step + 6) % (2 * Stripe);
        using Graphics graphics = Graphics.FromHwnd(window);
        Rectangle all = Rectangle.Round(graphics.VisibleClipBounds);
        for (int x = step - 2 * Stripe; x < all.Width; x += 2 * Stripe)
        {
            graphics.FillRectangle(Brushes.RoyalBlue, x, 0, Stripe, all.Height);
            graphics.FillRectangle(Brushes.Orange, x + Stripe, 0, Stripe, all.Height);
        }
    }

    // The value after this name, or "".
    private static string Find(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        if (index < 0) return "";
        return args[index + 1];
    }

    private static nint OnMessage(nint window, uint message, nint first, nint second)
    {
        if (message == WM_DESTROY) Application.Exit();
        return DefWindowProc(window, message, first, second);
    }
}
