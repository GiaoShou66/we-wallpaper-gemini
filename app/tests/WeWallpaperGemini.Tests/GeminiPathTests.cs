// Tests that only the program of the Gemini app counts as Gemini.
using WeWallpaperGemini.Core;
using Xunit;

namespace WeWallpaperGemini.Tests;

public sealed class GeminiPathTests
{
    [Theory]
    [InlineData(@"D:\Local\Google\Gemini\app-1.29.3\Gemini.exe", true)]
    [InlineData(@"D:\Local\google\gemini\app-2.0.0\GEMINI.EXE", true)]
    [InlineData(@"D:\Tools\Gemini\Gemini.exe", false)]
    [InlineData(@"D:\Tools\NotGoogle\Gemini\Gemini.exe", false)]
    [InlineData(@"D:\Tools\Google\Gemini Tools\Gemini.exe", false)]
    [InlineData(@"D:\Local\Google\Gemini\app-1.29.3\Helper.exe", false)]
    [InlineData("", false)] // Windows does not tell the path
    public void KnowsTheProgramByItsFolderAndName(string program, bool wanted)
    {
        Assert.Equal(wanted, GeminiPath.IsGemini(program));
    }
}
