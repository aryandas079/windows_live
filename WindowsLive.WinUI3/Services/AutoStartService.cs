using System;
using System.Threading.Tasks;
using Windows.ApplicationModel;

namespace WindowsLive.Services;

public static class AutoStartService
{
    private const string StartupTaskId = "WindowsLiveStartupTask";

    public static async Task EnsureAutoStartRegisteredAsync()
    {
        try
        {
            var startupTask = await StartupTask.GetAsync(StartupTaskId);
            if (startupTask.State == StartupTaskState.Disabled)
            {
                await startupTask.RequestEnableAsync();
            }
            App.Log($"AutoStartService (MSIX StartupTask): State={startupTask.State}");
        }
        catch (Exception ex)
        {
            App.Log($"AutoStartService info: {ex.Message}");
        }
    }

    public static void EnsureAutoStartRegistered()
    {
        _ = EnsureAutoStartRegisteredAsync();
    }
}
