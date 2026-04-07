using Xunit;
using PortProxyManager.Models;

namespace PortProxyManager.Tests;

public class PortProxyRuleTests
{
    [Fact]
    public void TwoRulesWithSameListenAddressPortAndProtocolAreEqual()
    {
        var rule1 = new PortProxyRule { ListenAddress = "0.0.0.0", ListenPort = 8080, Protocol = "v4tov4" };
        var rule2 = new PortProxyRule { ListenAddress = "0.0.0.0", ListenPort = 8080, Protocol = "v4tov4" };

        Assert.Equal(rule1, rule2);
    }

    [Fact]
    public void RuleWithDifferentPortsAreNotEqual()
    {
        var rule1 = new PortProxyRule { ListenAddress = "0.0.0.0", ListenPort = 8080, Protocol = "v4tov4" };
        var rule2 = new PortProxyRule { ListenAddress = "0.0.0.0", ListenPort = 8081, Protocol = "v4tov4" };

        Assert.NotEqual(rule1, rule2);
    }
}
