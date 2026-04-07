using System;
using System.Threading.Tasks;
using PortProxyManager.Models;

namespace PortProxyManager.Services;

public interface IFirewallService
{
    Task<bool> AddInboundRuleAsync(PortProxyRule rule);
    Task<bool> RemoveRuleAsync(string ruleName);
    Task<FirewallRuleInfo?> GetRuleStatusAsync(string ruleName);
}

public class FirewallService : IFirewallService
{
    public async Task<bool> AddInboundRuleAsync(PortProxyRule rule)
    {
        var ruleName = $"PortProxy_{rule.ListenPort}_{rule.Protocol}";
        var args = $"advfirewall firewall add rule name=\"{ruleName}\" dir=in action=allow " +
                   $"protocol=tcp localport={rule.ListenPort} enable=yes";

        return await ExecuteNetshCommandAsync(args);
    }

    public async Task<bool> RemoveRuleAsync(string ruleName)
    {
        var args = $"advfirewall firewall delete rule name=\"{ruleName}\"";
        return await ExecuteNetshCommandAsync(args);
    }

    public async Task<FirewallRuleInfo?> GetRuleStatusAsync(string ruleName)
    {
        var args = $"advfirewall firewall show rule name=\"{ruleName}\"";

        try
        {
            var output = await ExecuteNetshCommandRawAsync(args);
            var enabled = output.Contains("Enabled:                 Yes");
            return new FirewallRuleInfo(ruleName, enabled);
        }
        catch
        {
            return null;
        }
    }

    private async Task<bool> ExecuteNetshCommandAsync(string args)
    {
        try
        {
            await ExecuteNetshCommandRawAsync(args);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private async Task<string> ExecuteNetshCommandRawAsync(string args)
    {
        return await Task.Run(() =>
        {
            var psi = new System.Diagnostics.ProcessStartInfo("netsh.exe", args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(psi);
            if (process == null) throw new InvalidOperationException("Failed to start netsh");

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
                throw new InvalidOperationException($"netsh exited with code {process.ExitCode}");

            return output;
        });
    }
}
