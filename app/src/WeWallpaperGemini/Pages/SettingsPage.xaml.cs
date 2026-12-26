// The Settings page. Every change works at once, so there is no Save button.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WeWallpaperGemini.Core;

namespace WeWallpaperGemini.Pages;

public partial class SettingsPage : UserControl, IPage
{
    private readonly Controller controller;
    private bool isRefreshing = true; // the controls change now, but not because of the user
    private bool isReadingKeys; // the next keys are the new hotkey

    internal SettingsPage(Controller controller)
    {
        this.controller = controller;
        InitializeComponent();
        OpacitySlider.Minimum = Config.LowestOpacity;
    }

    public void Refresh()
    {
        isRefreshing = true;
        Settings settings = controller.Settings;
        OnBox.IsChecked = settings.On;
        OpacitySlider.Value = settings.Opacity;
        OpacityText.Text = settings.Opacity + "%";
        SoundBox.IsChecked = settings.Sound;
        FollowBox.IsChecked = settings.FollowDesktop;
        StartupBox.IsChecked = Startup.IsOn;
        if (!isReadingKeys) HotkeyText.Text = Texts.Get("onOffText", settings.Hotkey);
        isRefreshing = false;
    }

    private void ChangeSettings(object sender, RoutedEventArgs change)
    {
        if (isRefreshing) return;
        controller.Change(controller.Settings with
        {
            On = OnBox.IsChecked == true,
            Opacity = (int)Math.Round(OpacitySlider.Value),
            Sound = SoundBox.IsChecked == true,
            FollowDesktop = FollowBox.IsChecked == true,
        });
    }

    private void ChangeStartup(object sender, RoutedEventArgs change)
    {
        if (isRefreshing) return;
        Startup.Set(StartupBox.IsChecked == true);
        Refresh(); // shows what Windows really has now
    }

    private void StartReadingKeys(object sender, RoutedEventArgs click)
    {
        isReadingKeys = true;
        controller.PauseHotkey(); // else the old hotkey would still turn the wallpaper on and off
        HotkeyText.Text = Texts.Get("pressKeys");
    }

    private void ReadKey(object sender, KeyEventArgs pressed)
    {
        if (!isReadingKeys) return;
        pressed.Handled = true;
        Key key = pressed.Key;
        if (key == Key.System) key = pressed.SystemKey; // Alt is down
        if (key == Key.ImeProcessed) key = pressed.ImeProcessedKey;
        string hotkey = Hotkey.Write((uint)Keyboard.Modifiers, (uint)KeyInterop.VirtualKeyFromKey(key));
        if (key == Key.Escape) FinishReadingKeys(controller.Settings.Hotkey);
        else if (hotkey != "") FinishReadingKeys(hotkey);
    }

    // The user clicked somewhere else.
    private void StopReadingKeys(object sender, KeyboardFocusChangedEventArgs change)
    {
        if (isReadingKeys) FinishReadingKeys(controller.Settings.Hotkey);
    }

    private void FinishReadingKeys(string hotkey)
    {
        isReadingKeys = false;
        bool isFree = controller.ChangeHotkey(hotkey);
        Refresh();
        if (!isFree) HotkeyText.Text = Texts.Get("problemHotkey", hotkey);
    }
}
