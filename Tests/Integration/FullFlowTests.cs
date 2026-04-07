using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using Moq;
using PortProxyManager.ViewModels;
using PortProxyManager.Services;
using PortProxyManager.Models;

namespace PortProxyManager.Tests.Integration;

public class FullFlowTests
{
    [Fact]
    public async Task AddRuleFlowWorks()
    {
        var netshMock = new Mock<INetshService>();
        var stateMock = new Mock<IRuleStateService>();

        netshMock.Setup(x => x.AddRuleAsync(It.IsAny<PortProxyRule>())).ReturnsAsync(true);
        stateMock.Setup(x => x.SaveRulesAsync(It.IsAny<List<PortProxyRule>>())).Returns(Task.CompletedTask);

        var vm = new MainViewModel(netshMock.Object, stateMock.Object);
        var newRule = new PortProxyRule { ListenPort = 8080, TargetPort = 80, TargetAddress = "localhost" };

        await vm.AddRuleCommand.ExecuteAsync(newRule);

        Assert.Contains(newRule, vm.Rules);
        netshMock.Verify(x => x.AddRuleAsync(newRule), Times.Once);
        stateMock.Verify(x => x.SaveRulesAsync(It.IsAny<List<PortProxyRule>>()), Times.Once);
    }

    [Fact]
    public async Task ToggleRuleEnabledFlowWorks()
    {
        var netshMock = new Mock<INetshService>();
        var stateMock = new Mock<IRuleStateService>();

        netshMock.Setup(x => x.DeleteRuleAsync(It.IsAny<PortProxyRule>())).ReturnsAsync(true);
        stateMock.Setup(x => x.SaveRulesAsync(It.IsAny<List<PortProxyRule>>())).Returns(Task.CompletedTask);

        var vm = new MainViewModel(netshMock.Object, stateMock.Object);
        var rule = new PortProxyRule { ListenPort = 8080, TargetPort = 80, IsEnabled = true };
        vm.Rules.Add(rule);

        await vm.ToggleRuleEnabledCommand.ExecuteAsync(rule);

        Assert.False(rule.IsEnabled);
        netshMock.Verify(x => x.DeleteRuleAsync(rule), Times.Once);
    }
}
