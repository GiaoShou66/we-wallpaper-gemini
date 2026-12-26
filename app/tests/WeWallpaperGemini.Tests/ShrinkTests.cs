// Tests of the place where Windows draws Gemini small. The numbers come from a recording of the screen.
using System;
using System.Drawing;
using WeWallpaperGemini.Core;
using Xunit;

namespace WeWallpaperGemini.Tests;

public sealed class ShrinkTests
{
    private const double Small = 250 / 1300.0;
    private static readonly Rectangle window = new(534, 45, 1286, 493); // of 1300 x 500, without the invisible border
    private static readonly Point held = new(426, 15); // the mouse is at 960, 60

    [Fact]
    public void KeepsTheFullSize()
    {
        Assert.Equal(window, Shrink.Place(window, held, 1));
    }

    [Fact]
    public void IsSmallAroundTheMouse()
    {
        Assert.Equal(new Rectangle(878, 57, 247, 95), Shrink.Place(window, held, Small));
    }

    // How large Windows draws Gemini, some milliseconds after the start.
    [Theory]
    [InlineData(13, 0.69, 0.478)]
    [InlineData(41, 0.447, 0.741)]
    [InlineData(71, 0.319, 0.873)]
    [InlineData(100, 0.245, 0.946)]
    [InlineData(131, 0.207, 0.986)]
    [InlineData(5000, 0.193, 1)]
    public void IsAsLargeAsGemini(int milliseconds, double shrinking, double growing)
    {
        TimeSpan since = TimeSpan.FromMilliseconds(milliseconds);
        Assert.InRange(Shrink.Scale(1, Small, since), shrinking - 0.04, shrinking + 0.04);
        Assert.InRange(Shrink.Scale(Small, 1, since), growing - 0.04, growing + 0.04);
    }

    [Fact]
    public void StartsAndEndsAtTheRightSize()
    {
        Assert.Equal(Small, Shrink.Scale(Small, 1, TimeSpan.Zero));
        Assert.Equal(1, Shrink.Scale(Small, 1, TimeSpan.FromMilliseconds(200)));
        Assert.Equal(Small, Shrink.Scale(1, Small, TimeSpan.FromMilliseconds(200)));
    }
}
