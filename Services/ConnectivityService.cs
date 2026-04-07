using System;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using PortProxyManager.Models;

namespace PortProxyManager.Services;

public class ConnectivityTestResult
{
    public bool IsReachable { get; set; }
    public int? LatencyMs { get; set; }
    public string? ErrorMessage { get; set; }
}

public interface IConnectivityService
{
    Task<ConnectivityTestResult> TestConnectivityAsync(PortProxyRule rule);
}

public class ConnectivityService : IConnectivityService
{
    private const int TimeoutMs = 3000;

    public async Task<ConnectivityTestResult> TestConnectivityAsync(PortProxyRule rule)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            using (var cts = new CancellationTokenSource(TimeoutMs))
            using (var client = new TcpClient())
            {
                await client.ConnectAsync(rule.TargetAddress, rule.TargetPort, cts.Token);
                sw.Stop();

                return new ConnectivityTestResult
                {
                    IsReachable = true,
                    LatencyMs = (int)sw.ElapsedMilliseconds
                };
            }
        }
        catch (OperationCanceledException)
        {
            return new ConnectivityTestResult
            {
                IsReachable = false,
                ErrorMessage = "Connection timeout (3s)"
            };
        }
        catch (Exception ex)
        {
            return new ConnectivityTestResult
            {
                IsReachable = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
