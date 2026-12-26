// Tells by its path if a program is the Gemini app, because other programs can have the same file name.
using System;
using System.IO;

namespace WeWallpaperGemini.Core;

public static class GeminiPath
{
    // Such as %LOCALAPPDATA%\Google\Gemini\app-1.29.3\Gemini.exe. Every update changes the folder of the version.
    public static bool IsGemini(string program)
    {
        if (!program.Contains(Config.GeminiFolder, StringComparison.OrdinalIgnoreCase)) return false;
        return string.Equals(Path.GetFileName(program), Config.GeminiProgram, StringComparison.OrdinalIgnoreCase);
    }
}
