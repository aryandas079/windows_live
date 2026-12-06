using System;
using System.IO;
using System.Text.Json;

namespace WindowsLive.Models;

public class IslandSettings
{
    // Behavior
    public bool IsNotchAttachedMode { get; set; } = true; // true = Attached Notch, false = Floating Pill
    public bool HideInMaximizedOrFullScreen { get; set; } = true;
    public bool RevealOnWebcamHover { get; set; } = true;
    public double WebcamHoverHeight { get; set; } = 22.0;
    public bool AutoExpandOnHover { get; set; } = true;
    public bool LaunchOnStartup { get; set; } = true;

    // Appearance
    public double CompactWidth { get; set; } = 160.0;
    public double CompactHeight { get; set; } = 36.0;
    public double CornerRadius { get; set; } = 16.0;
    public bool UseSystemAccent { get; set; } = true;
    public string CustomAccentHex { get; set; } = "#0078D7";
    public bool ShowShadow { get; set; } = true;

    // Modules
    public bool EnableMediaAndLyrics { get; set; } = true;
    public bool EnableNotifications { get; set; } = true;
    public bool EnableTimersAndAlarms { get; set; } = true;
    public bool EnableRecordingIndicators { get; set; } = true;
    public bool EnablePrivacyDots { get; set; } = true;
    public bool EnableBatteryAndPower { get; set; } = true;
    public bool EnableBluetooth { get; set; } = true;
    public bool EnableWifi { get; set; } = true;
    public bool EnableDragDropClipboard { get; set; } = true;
    public bool EnableWeatherAndClock { get; set; } = true;

    // Weather sync
    public string WeatherCity { get; set; } = "Silchar";
    public bool WeatherUseCelsius { get; set; } = true;
}

public static class SharedSettingsStore
{
    public static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".windowslive");

    public static string SettingsFilePath => Path.Combine(SettingsDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public static IslandSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                string json = File.ReadAllText(SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<IslandSettings>(json);
                if (loaded != null) return loaded;
            }
        }
        catch { }
        return new IslandSettings();
    }

    public static void Save(IslandSettings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            string json = JsonSerializer.Serialize(settings, JsonOpts);
            File.WriteAllText(SettingsFilePath, json);
        }
        catch { }
    }
}
