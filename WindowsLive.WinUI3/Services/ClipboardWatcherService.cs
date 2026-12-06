using System;
using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;

namespace WindowsLive.Services;

public class ClipboardWatcherService
{
    public event Action<string>? ClipboardTextChanged;
    private readonly DispatcherTimer _pollTimer;
    private string _lastText = string.Empty;
    public string LastCopiedText => _lastText;

    public ClipboardWatcherService()
    {
        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _pollTimer.Tick += OnTick;
        _pollTimer.Start();
    }

    private async void OnTick(object? sender, object e)
    {
        try
        {
            var dataPackageView = Clipboard.GetContent();
            if (dataPackageView != null && dataPackageView.Contains(StandardDataFormats.Text))
            {
                string text = (await dataPackageView.GetTextAsync()).Trim();
                if (!string.IsNullOrEmpty(text) && text != _lastText)
                {
                    _lastText = text;
                    ClipboardTextChanged?.Invoke(_lastText);
                }
            }
        }
        catch { }
    }
}
