using System.Collections.Generic;
using System.Threading.Tasks;
using PortProxyManager.Models;

namespace PortProxyManager.Services;

public interface INetshService
{
    Task<List<PortProxyRule>> GetAllRulesAsync();
    Task<bool> AddRuleAsync(PortProxyRule rule);
    Task<bool> DeleteRuleAsync(PortProxyRule rule);
    Task<string> GetRawOutputAsync(string args);
}

public class NetshService : INetshService
{
    private const string NetshPath = "netsh.exe";

    public async Task<List<PortProxyRule>> GetAllRulesAsync()
    {
        var output = await GetRawOutputAsync("interface portproxy show all");
        return ParseRulesFromOutput(output);
    }

    public async Task<bool> AddRuleAsync(PortProxyRule rule)
    {
        var args = $"interface portproxy add {rule.Protocol} listenport={rule.ListenPort} " +
                   $"listenaddress={rule.ListenAddress} connectport={rule.TargetPort} " +
                   $"connectaddress={rule.TargetAddress}";

        try
        {
            await GetRawOutputAsync(args);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DeleteRuleAsync(PortProxyRule rule)
    {
        var args = $"interface portproxy delete {rule.Protocol} listenport={rule.ListenPort} " +
                   $"listenaddress={rule.ListenAddress}";

        try
        {
            await GetRawOutputAsync(args);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string> GetRawOutputAsync(string args)
    {
        return await Task.Run(() =>
        {
            var psi = new System.Diagnostics.ProcessStartInfo(NetshPath, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(psi);
            if (process == null) throw new InvalidOperationException("Failed to start netsh process");

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
                throw new InvalidOperationException($"netsh exited with code {process.ExitCode}");

            return output;
        });
    }

    private static List<PortProxyRule> ParseRulesFromOutput(string output)
    {
        var rules = new List<PortProxyRule>();
        var lines = output.Split('\n');

        // 简单正则解析（实际需要针对 netsh 输出格式调整）
        var regex = new System.Text.RegularExpressions.Regex(
            @"(?<proto>v\dtos\d)\s+(?<laddr>[\d\.]+)\s+(?<lport>\d+)\s+(?<caddr>[\d\.]+)\s+(?<cport>\d+)");

        foreach (var line in lines)
        {
            var match = regex.Match(line);
            if (match.Success)
            {
                rules.Add(new PortProxyRule
                {
                    Protocol = match.Groups["proto"].Value,
                    ListenAddress = match.Groups["laddr"].Value,
                    ListenPort = int.Parse(match.Groups["lport"].Value),
                    TargetAddress = match.Groups["caddr"].Value,
                    TargetPort = int.Parse(match.Groups["cport"].Value),
                    IsEnabled = true
                });
            }
        }

        return rules;
    }
}
