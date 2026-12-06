$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('WindowsLive.SettingsSync.' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null

# Compile the production settings code with only its storage directory redirected.
# This exercises real file replacement and watcher events without touching user settings.
$model = Get-Content (Join-Path $projectRoot 'Models/IslandSettings.cs') -Raw
$model = $model.Replace('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".windowslive")', 'Path.Combine(AppContext.BaseDirectory, "test-settings")')
Set-Content (Join-Path $testRoot 'IslandSettings.cs') $model
Copy-Item (Join-Path $projectRoot 'Services/SettingsService.cs') $testRoot
@'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
'@ | Set-Content (Join-Path $testRoot 'SettingsSync.csproj')
@'
using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using WindowsLive.Models;
using WindowsLive.Services;

namespace WindowsLive;
static class App { public static void Log(string value) { } }
static class Program
{
    static int checks;
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine($"PASS: {name}");
        checks++;
    }
    static void Pump(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
    static void WaitFor(Func<bool> condition)
    {
        var until = DateTime.UtcNow.AddSeconds(5);
        while (!condition() && DateTime.UtcNow < until) Pump(30);
    }
    [STAThread]
    static void Main()
    {
        Check(!SharedSettingsStore.TryLoad(out _), "Missing settings are detected");
        var settings = new IslandSettings();
        foreach (var prop in typeof(IslandSettings).GetProperties())
        {
            if (prop.PropertyType == typeof(bool)) prop.SetValue(settings, !(bool)prop.GetValue(settings)!);
            if (prop.PropertyType == typeof(double)) prop.SetValue(settings, (double)prop.GetValue(settings)! + 1);
            if (prop.PropertyType == typeof(string)) prop.SetValue(settings, "test-" + prop.Name);
        }
        SharedSettingsStore.Save(settings);
        Check(JsonSerializer.Serialize(settings) == JsonSerializer.Serialize(SharedSettingsStore.Load()),
            "Every customizer setting round-trips to the notch schema");
        Check(Directory.GetFiles(SharedSettingsStore.SettingsDirectory, "*.tmp").Length == 0,
            "Atomic save cleans temporary files");
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var service = new SettingsService(dispatcher);
        int events = 0;
        bool uiThread = true;
        service.SettingsChanged += _ => { events++; uiThread &= dispatcher.CheckAccess(); };
        settings.CompactWidth = 211;
        SharedSettingsStore.Save(settings);
        WaitFor(() => service.Current.CompactWidth == 211);
        Check(service.Current.CompactWidth == 211 && events > 0, "Atomic replacement reaches the running notch");
        for (int i = 0; i < 40; i++)
        {
            settings.CompactWidth = 140 + i;
            SharedSettingsStore.Save(settings);
        }
        WaitFor(() => service.Current.CompactWidth == 179);
        Check(service.Current.CompactWidth == 179, "Rapid slider saves deliver the final value");
        int before = events;
        File.WriteAllText(SharedSettingsStore.SettingsFilePath, "{");
        Pump(1000);
        Check(service.Current.CompactWidth == 179 && events == before,
            "Malformed or partial writes retain the last good settings");
        settings.CompactWidth = 199;
        SharedSettingsStore.Save(settings);
        WaitFor(() => service.Current.CompactWidth == 199);
        Check(service.Current.CompactWidth == 199, "Valid save recovers after malformed JSON");
        File.Delete(SharedSettingsStore.SettingsFilePath);
        Pump(200);
        settings.CompactWidth = 201;
        SharedSettingsStore.Save(settings);
        WaitFor(() => service.Current.CompactWidth == 201);
        Check(service.Current.CompactWidth == 201, "Delete and recreate reloads settings");
        Check(uiThread, "Reload notifications run on the UI dispatcher");
        service.Dispose();
        before = events;
        settings.CompactWidth = 205;
        SharedSettingsStore.Save(settings);
        Pump(250);
        Check(events == before, "Disposal stops watcher callbacks");
        Console.WriteLine($"{checks} settings sync checks passed.");
    }
}
'@ | Set-Content (Join-Path $testRoot 'Program.cs')
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
dotnet run --project (Join-Path $testRoot 'SettingsSync.csproj') -c Release --disable-build-servers
if ($LASTEXITCODE -ne 0) { throw 'Settings synchronization checks failed.' }
