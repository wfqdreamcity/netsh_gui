using System.Collections.Generic;

namespace PortProxyManager.Models;

public class PortProxyRule
{
    public int Id { get; set; } = new Random().Next();

    public string ListenAddress { get; set; } = "0.0.0.0";

    public int ListenPort { get; set; }

    public string TargetAddress { get; set; }

    public int TargetPort { get; set; }

    public string Protocol { get; set; } = "v4tov4"; // v4tov4, v4tov6, v6tov4, v6tov6

    public bool IsEnabled { get; set; } = true;

    public bool SyncFirewall { get; set; } = true;

    public string? Notes { get; set; }

    public override bool Equals(object? obj)
    {
        if (obj is not PortProxyRule other) return false;
        return ListenAddress == other.ListenAddress &&
               ListenPort == other.ListenPort &&
               Protocol == other.Protocol;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(ListenAddress, ListenPort, Protocol);
    }
}

public class RuleSet
{
    public List<PortProxyRule> Rules { get; set; } = [];
    public long Version { get; set; } = 1;
    public DateTime LastModified { get; set; } = DateTime.UtcNow;
}
