using GestureSample.Maui.Models;
using Microsoft.Maui.Storage;

namespace GestureSample.Maui.Handlers;

public static class GripSoundPreferences
{
    // Shared by the user settings, Gripping menu and every stage on this device.
    private static string Key(string name) => $"grip_audio_{LanguagePreferences.UserId?.ToString("D") ?? "guest"}_{name}";

    public static bool Enabled
    {
        get => Preferences.Default.Get(Key("enabled"), 1) != 0;
        set => Preferences.Default.Set(Key("enabled"), value ? 1 : 0);
    }

    public static GripInstrument Instrument
    {
        get => Preferences.Default.Get(Key("instrument"), 0) == (int)GripInstrument.Acoustic
            ? GripInstrument.Acoustic : GripInstrument.Rhodes;
        set => Preferences.Default.Set(Key("instrument"), (int)value);
    }

    public static GripInstrument? Current => Enabled ? Instrument : null;
}
