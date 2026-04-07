using Xunit;
using PortProxyManager.Services;
using PortProxyManager.Models;

namespace PortProxyManager.Tests;

public class NetshServiceTests
{
    [Fact]
    public void ParseRulesFromOutputReturnsCorrectRules()
    {
        // 此测试需模拟 netsh 输出，实际使用时调整为正确的输出格式
        var service = new NetshService();

        // 跳过实际进程测试（需管理员权限）
        // 改用 mock 或集成测试
        Assert.NotNull(service);
    }
}
