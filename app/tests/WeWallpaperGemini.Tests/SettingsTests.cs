// Tests of settings.json and of the hotkey text.
using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WeWallpaperGemini.Core;
using Xunit;

namespace WeWallpaperGemini.Tests;

public sealed class SettingsTests
{
    // Runs before every test, so no test writes into the user's own folder.
    [ModuleInitializer]
    internal static void UseOwnFolder()
    {
        Config.DataFolder = Path.Combine(Path.GetTempPath(), "we-wallpaper-gemini tests " + Environment.ProcessId);
        AppDomain.CurrentDomain.ProcessExit += (sender, end) =>
        {
            if (Directory.Exists(Config.DataFolder)) Directory.Delete(Config.DataFolder, true);
        };
    }

    [Fact]
    public void StartsWithTheDefaults()
    {
        Settings settings = SettingsFile.Read("");
        Assert.True(settings.On);
        Assert.False(settings.Sound);
        Assert.Equal(85, settings.Opacity);
        Assert.Equal("Ctrl+Alt+G", settings.Hotkey);
    }

    [Fact]
    public void ReadsWhatItWrites()
    {
        Settings settings = new()
        {
            On = false, Wallpaper = @"D:\my ""best"" 桌布\project.json", FollowDesktop = true, Opacity = 70, Sound = true,
            Hotkey = "Ctrl+Shift+F9", Pictures = new[] { @"C:\圖片\海 1.jpg", @"C:\b.png" },
        };
        Settings read = SettingsFile.Read(SettingsFile.Write("", settings));
        Assert.Equal(settings.Pictures, read.Pictures);
        Assert.Equal(settings, read with { Pictures = settings.Pictures });
    }

    [Fact]
    public void KeepsFieldsThatItDoesNotKnow()
    {
        string old = """{ "schemaVersion": 7, "later": { "a": [1, 2] }, "opacity": 50 }""";
        string text = SettingsFile.Write(old, new Settings());
        using JsonDocument file = JsonDocument.Parse(text);
        Assert.Equal(7, file.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(2, file.RootElement.GetProperty("later").GetProperty("a").GetArrayLength());
        Assert.Equal(85, file.RootElement.GetProperty("opacity").GetInt32());
    }

    [Theory]
    [InlineData("0", 40)]
    [InlineData("-1000", 40)]
    [InlineData("39", 40)]
    [InlineData("70", 70)]
    [InlineData("1000", 100)]
    [InlineData("70.5", 85)]
    [InlineData("1e99", 85)]
    [InlineData("\"70\"", 85)]
    [InlineData("null", 85)]
    [InlineData("[70]", 85)]
    public void OpacityIsNeverBelow40(string number, int expected)
    {
        Assert.Equal(expected, SettingsFile.Read("{ \"opacity\": " + number + " }").Opacity);
    }

    [Theory]
    [InlineData("""{ "on": "no", "wallpaper": 5, "hotkey": "B", "pictures": "a.jpg" }""")]
    [InlineData("""{ "on": null, "wallpaper": "a\\project.json", "hotkey": "Win+L", "pictures": [1, null] }""")]
    [InlineData("""{ "wallpaper": "\\\\server\\share\\project.json", "pictures": ["\\\\server\\share\\a.jpg", "//server/a.jpg"] }""")]
    public void StrangeValuesGiveTheDefaults(string text)
    {
        Settings read = SettingsFile.Read(text);
        Assert.Empty(read.Pictures);
        Assert.Equal(new Settings(), read with { Pictures = new Settings().Pictures }, SameValues);
    }

    [Theory]
    [InlineData("{ on: true }")]
    [InlineData("[]")]
    [InlineData("5")]
    [InlineData("""{ "on": true, "on": false }""")]
    [InlineData("""{ "wallpaper": "\ud800" }""")]
    public void RefusesDamagedText(string text)
    {
        Assert.ThrowsAny<JsonException>(() => SettingsFile.Read(text));
    }

    [Fact]
    public void KeepsACopyOfADamagedFile()
    {
        DataFile.Write("settings.json", "{ typed by hand");
        SettingsFile.Save(new Settings { Opacity = 55 });
        Assert.Equal(55, SettingsFile.Load().Opacity);
        Assert.Equal("{ typed by hand", DataFile.Read("settings.damaged.json"));
    }

    [Fact]
    public void DeletesFilesAndFolders()
    {
        string folder = Path.Combine(Config.DataFolder, "gone");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "inside.txt"), "");
        DataFile.Write("gone.json", "{}");
        DataFile.Delete("gone");
        DataFile.Delete("gone.json");
        DataFile.Delete("never there");
        Assert.False(Directory.Exists(folder));
        Assert.Equal("", DataFile.Read("gone.json"));
    }

    // Another program can read a file at the moment when the app replaces it.
    [Fact]
    public async Task WritesWhileAnotherProgramReads()
    {
        DataFile.Write("busy.json", "0");
        using CancellationTokenSource end = new();
        Task reader = Task.Run(() =>
        {
            while (!end.IsCancellationRequested) Assert.NotEqual("", DataFile.Read("busy.json"));
        }, TestContext.Current.CancellationToken);
        for (int i = 1; i <= 100; i++) DataFile.Write("busy.json", i.ToString());
        end.Cancel();
        await reader;
        Assert.Equal("100", DataFile.Read("busy.json"));
    }

    [Theory]
    [InlineData("Ctrl+Alt+G", 3, 0x47)]
    [InlineData("Alt+7", 1, 0x37)]
    [InlineData("Ctrl+Alt+Shift+F12", 7, 0x7B)]
    [InlineData("Ctrl+F1", 2, 0x70)]
    public void ReadsHotkeys(string text, uint expectedModifiers, uint expectedKey)
    {
        Assert.True(Hotkey.TryRead(text, out uint modifiers, out uint key));
        Assert.Equal((expectedModifiers, expectedKey), (modifiers, key));
        Assert.Equal(text, Hotkey.Write(modifiers, key));
    }

    [Theory]
    [InlineData("")]
    [InlineData("B")]
    [InlineData("Shift+B")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+b")]
    [InlineData("Ctrl+F0")]
    [InlineData("Ctrl+F13")]
    [InlineData("Win+Ctrl+B")]
    [InlineData("Ctrl+B+Alt")]
    [InlineData("Ctrl+星")]
    public void RefusesOtherHotkeys(string text)
    {
        Assert.False(Hotkey.TryRead(text, out _, out _));
    }

    // Two empty lists are not equal for a record, although nothing differs.
    private static bool SameValues(Settings one, Settings two)
    {
        return one with { Pictures = two.Pictures } == two;
    }
}
