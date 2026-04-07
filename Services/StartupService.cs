using System;
using Microsoft.Win32;

namespace PortProxyManager.Services;

public interface IStartupService
{
    bool IsStartupEnabled();
    void EnableStartup();
    void DisableStartup();
}

public class StartupService : IStartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "PortProxyManager";

    public bool IsStartupEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(AppName) != null;
        }
        catch
        {
            return false;
        }
    }

    public void EnableStartup()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
            if (key == null) return;

            var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
            if (exePath != null)
                key.SetValue(AppName, exePath);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to enable startup", ex);
        }
    }

    public void DisableStartup()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
            if (key == null) return;

            key.DeleteValue(AppName, false);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to disable startup", ex);
        }
    }
}
