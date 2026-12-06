using System;
using System.IO;
using System.Windows.Threading;
using WindowsLive.Models;

namespace WindowsLive.Services;

public class SettingsService : IDisposable
{
    public event Action<IslandSettings>? SettingsChanged;
    public IslandSettings Current { get; private set; }

    private FileSystemWatcher? _watcher;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _debounceTimer;
    private bool _disposed;
    private int _retryCount;

    public SettingsService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _debounceTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(120)
        };
        _debounceTimer.Tick += (_, _) => ReloadSettings();
        Current = SharedSettingsStore.Load();
        if (!File.Exists(SharedSettingsStore.SettingsFilePath))
        {
            SharedSettingsStore.Save(Current);
        }
        StartWatcher();
    }

    private void StartWatcher()
    {
        try
        {
            Directory.CreateDirectory(SharedSettingsStore.SettingsDirectory);
            _watcher = new FileSystemWatcher(SharedSettingsStore.SettingsDirectory, "settings.json")
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.Size | NotifyFilters.FileName
            };
            _watcher.Changed += OnFileEvent;
            _watcher.Created += OnFileEvent;
            _watcher.Renamed += OnFileEvent;
            _watcher.Deleted += OnFileEvent;
            _watcher.EnableRaisingEvents = true;
        }
        catch (Exception ex)
        {
            App.Log($"SettingsService watcher error: {ex.Message}");
        }
    }

    private void OnFileEvent(object sender, FileSystemEventArgs e)
    {
        if (_disposed || _dispatcher.HasShutdownStarted) return;
        _dispatcher.BeginInvoke(new Action(() =>
        {
            if (_disposed) return;
            _retryCount = 0;
            _debounceTimer.Stop();
            _debounceTimer.Start();
        }));
    }

    private void ReloadSettings()
    {
        _debounceTimer.Stop();
        if (_disposed) return;
        if (!SharedSettingsStore.TryLoad(out var settings))
        {
            // Keep the last good settings during partial writes or file replacement.
            if (++_retryCount <= 5) _debounceTimer.Start();
            return;
        }
        Current = settings;
        App.Log("SettingsService: reloaded settings.json from disk");
        SettingsChanged?.Invoke(Current);
    }

    public void SaveCurrent()
    {
        SharedSettingsStore.Save(Current);
    }

    public void Dispose()
    {
        _disposed = true;
        _debounceTimer.Stop();
        _watcher?.Dispose();
    }
}
