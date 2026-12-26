// Windows 11 draws a window very small while the user holds it over the bar at the top of the screen.
// The window still reports its full size, so this finds the place where Windows draws it.
using System;
using System.Drawing;

namespace WeWallpaperGemini.Core;

public static class Shrink
{
    public const int SmallWidth = 250; // for every window, on a screen with 96 dots per inch
    private static readonly TimeSpan length = TimeSpan.FromMilliseconds(167);

    // The size on the way from one to another. Windows starts fast and ends slowly.
    public static double Scale(double from, double to, TimeSpan since)
    {
        if (since >= length) return to;
        double time = since / length;
        return from + (to - from) * (3 * Math.Pow(time, 2.0 / 3) - 2 * time);
    }

    // The mouse stays over the point of the window that it holds. That point is from the left top corner of the window.
    public static Rectangle Place(Rectangle window, Point held, double scale)
    {
        Point mouse = new(window.X + held.X, window.Y + held.Y);
        return Rectangle.FromLTRB(Move(window.Left, mouse.X, scale), Move(window.Top, mouse.Y, scale),
            Move(window.Right, mouse.X, scale), Move(window.Bottom, mouse.Y, scale));
    }

    private static int Move(int edge, int mouse, double scale)
    {
        return (int)Math.Round(mouse + (edge - mouse) * scale);
    }
}
