using System.Diagnostics;
using System.IO;

namespace WindowsLive.Models;

public readonly record struct OverlayStatus(int? ProcessId, bool IsReady, bool ExecutableExists, bool? IsVisible = null);

/// <summary>Controls only the overlay executable belonging to this installation.</summary>
public sealed class OverlayProcessController
{
    public string ExecutablePath { get; }
    private readonly SemaphoreSlim _commandGate = new(1, 1);
    public static string ReadyEventName(int processId) => $"Local\\WindowsLive_OverlayReady_{processId}";
    public static string VisibleEventName(int processId) => $"Local\\WindowsLive_OverlayVisible_{processId}";

    public OverlayProcessController(string executablePath) => ExecutablePath = Path.GetFullPath(executablePath);

    private List<Process> FindProcesses()
    {
        var matches = new List<Process>();
        using var current = Process.GetCurrentProcess();
        int sessionId = current.SessionId;
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ExecutablePath)))
        {
            try
            {
                if (!process.HasExited && process.SessionId == sessionId &&
                    string.Equals(process.MainModule?.FileName, ExecutablePath, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(process);
                    continue;
                }
            }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            process.Dispose();
        }
        return matches;
    }

    private static bool? ReadSignal(string name)
    {
        try
        {
            using var signal = EventWaitHandle.OpenExisting(name);
            return signal.WaitOne(0);
        }
        catch (WaitHandleCannotBeOpenedException) { return null; }
    }

    public Task<OverlayStatus> GetStatusAsync() => Task.Run(GetStatus);

    private OverlayStatus GetStatus()
    {
        var processes = FindProcesses();
        try
        {
            var process = processes.FirstOrDefault();
            return new OverlayStatus(process?.Id,
                process != null && ReadSignal(ReadyEventName(process.Id)) == true, File.Exists(ExecutablePath),
                process == null ? null : ReadSignal(VisibleEventName(process.Id)));
        }
        finally { foreach (var process in processes) process.Dispose(); }
    }

    public async Task<OverlayStatus> StartAsync()
    {
        await _commandGate.WaitAsync();
        try { return await StartCoreAsync(); }
        finally { _commandGate.Release(); }
    }

    private async Task<OverlayStatus> StartCoreAsync()
    {
        if (!File.Exists(ExecutablePath)) throw new FileNotFoundException("The notch executable was not found.", ExecutablePath);
        var status = await GetStatusAsync();
        if (status.IsReady) return status;
        if (!status.ProcessId.HasValue)
        {
            using var launched = Process.Start(new ProcessStartInfo(ExecutablePath)
            {
                WorkingDirectory = Path.GetDirectoryName(ExecutablePath)!,
                UseShellExecute = false,
                CreateNoWindow = true
            }) ?? throw new InvalidOperationException("Windows could not start the notch.");
            status = status with { ProcessId = launched.Id };
        }

        var deadline = DateTime.UtcNow.AddSeconds(12);
        using var starting = Process.GetProcessById(status.ProcessId!.Value);
        while (DateTime.UtcNow < deadline)
        {
            if (starting.HasExited) throw new InvalidOperationException("The notch exited before its window was ready. Check the overlay log.");
            var current = await GetStatusAsync();
            if (current.IsReady) return current;
            await Task.Delay(100);
        }
        throw new TimeoutException("The notch did not finish starting. Use Restart to try again.");
    }

    public async Task<OverlayStatus> StopAsync()
    {
        await _commandGate.WaitAsync();
        try { return await StopCoreAsync(); }
        finally { _commandGate.Release(); }
    }

    private async Task<OverlayStatus> StopCoreAsync()
    {
        var processes = await Task.Run(FindProcesses);
        try
        {
            foreach (var process in processes)
            {
                if (process.HasExited) continue;
                process.Kill();
                await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
            }
        }
        finally { foreach (var process in processes) process.Dispose(); }
        var status = await GetStatusAsync();
        if (status.ProcessId.HasValue) throw new InvalidOperationException("The notch is still running. Try Stop again.");
        return status;
    }

    public async Task<OverlayStatus> RestartAsync()
    {
        await _commandGate.WaitAsync();
        try { await StopCoreAsync(); return await StartCoreAsync(); }
        finally { _commandGate.Release(); }
    }
}
