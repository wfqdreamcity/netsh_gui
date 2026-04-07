namespace PortProxyManager.Models;

public class FirewallRuleInfo
{
    public string RuleName { get; set; }

    public bool IsEnabled { get; set; }

    public string? Description { get; set; }

    public FirewallRuleInfo(string name, bool enabled, string? desc = null)
    {
        RuleName = name;
        IsEnabled = enabled;
        Description = desc;
    }
}
