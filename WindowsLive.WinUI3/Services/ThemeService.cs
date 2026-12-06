using System;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Microsoft.Win32;
using Windows.UI;

namespace WindowsLive.Services;

public class ThemeService
{
    public event Action? ThemeChanged;

    public bool IsDarkTheme { get; private set; } = true;
    public bool TransparencyEnabled { get; private set; } = true;
    public Color AccentColor { get; private set; }
    public SolidColorBrush AccentBrush { get; private set; } = new(Colors.DodgerBlue);

    public SolidColorBrush SurfaceDarkBrush { get; private set; } = new(Color.FromArgb(255, 10, 10, 12));
    public SolidColorBrush SurfaceBorderBrush { get; private set; } = new(Color.FromArgb(48, 255, 255, 255));
    public SolidColorBrush SubtleHoverBrush { get; private set; } = new(Color.FromArgb(38, 255, 255, 255));
    public SolidColorBrush TextPrimaryBrush { get; private set; } = new(Color.FromArgb(255, 255, 255, 255));
    public SolidColorBrush TextSecondaryBrush { get; private set; } = new(Color.FromArgb(160, 255, 255, 255));
    public SolidColorBrush CardBackgroundBrush { get; private set; } = new(Color.FromArgb(255, 24, 24, 28));
    public SolidColorBrush PlayButtonBackgroundBrush { get; private set; } = new(Colors.White);
    public SolidColorBrush PlayButtonForegroundBrush { get; private set; } = new(Color.FromArgb(255, 10, 10, 12));
    public SolidColorBrush CircleButtonBackgroundBrush { get; private set; } = new(Color.FromArgb(48, 255, 255, 255));

    public ThemeService()
    {
        App.Log("ThemeService constructor started");
        UpdateTheme();
        App.Log("ThemeService initial UpdateTheme completed");
    }

    public void UpdateTheme()
    {
        bool transparency = true;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key != null)
            {
                var transVal = key.GetValue("EnableTransparency");
                if (transVal is int intTrans)
                {
                    transparency = intTrans == 1;
                }
            }
        }
        catch { }

        IsDarkTheme = true;
        TransparencyEnabled = transparency;

        Color accent = Color.FromArgb(255, 0, 120, 215);
        try
        {
            using var dwmKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (dwmKey != null)
            {
                var col = dwmKey.GetValue("AccentColor") ?? dwmKey.GetValue("ColorizationColor");
                if (col is int abgr)
                {
                    byte r = (byte)(abgr & 0xFF);
                    byte g = (byte)((abgr >> 8) & 0xFF);
                    byte b = (byte)((abgr >> 16) & 0xFF);
                    accent = Color.FromArgb(255, r, g, b);
                }
            }
        }
        catch (Exception ex)
        {
            App.Log($"ThemeService: registry accent read failed: {ex.Message}");
        }

        AccentColor = accent;
        AccentBrush = new SolidColorBrush(AccentColor);

        SurfaceDarkBrush = new SolidColorBrush(Color.FromArgb(255, 10, 10, 12));
        SurfaceBorderBrush = new SolidColorBrush(Color.FromArgb(48, 255, 255, 255));
        SubtleHoverBrush = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255));
        TextPrimaryBrush = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));
        TextSecondaryBrush = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255));
        CardBackgroundBrush = new SolidColorBrush(Color.FromArgb(255, 24, 24, 28));
        PlayButtonBackgroundBrush = new SolidColorBrush(Colors.White);
        PlayButtonForegroundBrush = new SolidColorBrush(Color.FromArgb(255, 10, 10, 12));
        CircleButtonBackgroundBrush = new SolidColorBrush(Color.FromArgb(48, 255, 255, 255));

        ThemeChanged?.Invoke();
    }
}
