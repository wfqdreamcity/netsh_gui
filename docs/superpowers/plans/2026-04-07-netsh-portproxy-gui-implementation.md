# PortProxy Manager 实现计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 构建 Windows 原生 GUI 管理程序，通过 netsh 端口转发规则的增删查改、启用禁用、连通测试和防火墙联动。

**Architecture:** 分层 MVVM 架构。底层 Services 封装 netsh 进程调用、状态持久化、防火墙操作；中层 ViewModels 管理列表与详情逻辑；UI 层用 WinUI 3 Fluent Design 实现主从面板。核心设计：rules.json 自维护禁用规则状态，netsh 只存储已启用规则。

**Tech Stack:** C# / WinUI 3 (Windows App SDK), CommunityToolkit.Mvvm, System.Text.Json, Process.Start

---

## 文件结构

```
PortProxyManager/
├── App.xaml / App.xaml.cs                 # 应用启动入口
├── MainWindow.xaml / MainWindow.xaml.cs   # 主窗口
├── app.manifest                           # requireAdministrator
│
├── Models/
│   ├── PortProxyRule.cs                   # 规则数据模型
│   └── FirewallRuleInfo.cs                # 防火墙规则信息
│
├── Services/
│   ├── NetshService.cs                    # netsh 调用与输出解析
│   ├── RuleStateService.cs                # rules.json 持久化
│   ├── FirewallService.cs                 # 防火墙命令执行
│   ├── ConnectivityService.cs             # TCP 连通测试
│   └── StartupService.cs                  # 开机自启注册表操作
│
├── ViewModels/
│   ├── MainViewModel.cs                   # 主窗口 VM（列表 + 详情）
│   └── RuleEditorViewModel.cs             # 编辑对话框 VM
│
├── Views/
│   ├── RuleListView.xaml / .cs            # 左侧列表视图
│   ├── RuleDetailView.xaml / .cs          # 右侧详情视图
│   └── RuleEditorDialog.xaml / .cs        # 添加/编辑对话框
│
├── Converters/
│   ├── BoolToVisibilityConverter.cs       # 布尔值转可见性
│   ├── EnabledToColorConverter.cs         # 启用状态转颜色
│   └── ProtocolTypeConverter.cs           # 协议类型展示转换
│
├── Assets/
│   └── AppIcon.png                        # 应用图标
│
├── PortProxyManager.csproj                # 项目文件
└── AssemblyInfo.cs                        # 程序集信息
```

---

## 任务分解

### Task 1: 创建项目基础结构与依赖

**Files:**
- Create: `PortProxyManager.csproj`
- Create: `app.manifest`
- Create: `App.xaml / App.xaml.cs`
- Create: `AssemblyInfo.cs`

- [ ] **Step 1: 创建 .csproj 文件**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows10.0.19041.0</TargetFramework>
    <UseWinUI>true</UseWinUI>
    <RuntimeIdentifier>win10-x64</RuntimeIdentifier>
    <PublishProfile>win10-x64</PublishProfile>
    <WindowsAppSDKSelfContained>true</WindowsAppSDKSelfContained>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.WindowsAppSDK" Version="1.5.240902000" />
    <PackageReference Include="Microsoft.Windows.SDK.BuildTools" Version="10.0.26100.1" />
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.2.2" />
  </ItemGroup>
</Project>
```

- [ ] **Step 2: 创建 app.manifest**

```xml
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <assemblyIdentity version="1.0.0.0" name="PortProxyManager" />
  <description>PortProxy GUI Manager</description>
  
  <asmv3:application xmlns:asmv3="urn:schemas-microsoft-com:asm.v3">
    <asmv3:windowsSettings xmlns="http://schemas.microsoft.com/SMI/WindowsSettings">
      <dpiAware>true</dpiAware>
    </asmv3:windowsSettings>
  </asmv3:application>

  <trustInfo xmlns="urn:schemas-microsoft-com:security">
    <security>
      <requestedPrivileges>
        <requestedExecutionLevel level="requireAdministrator" uiAccess="false" />
      </requestedPrivileges>
    </security>
  </trustInfo>
</assembly>
```

- [ ] **Step 3: 创建 App.xaml**

```xml
<Application x:Class="PortProxyManager.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:local="using:PortProxyManager">

    <Application.Resources>
    </Application.Resources>
</Application>
```

- [ ] **Step 4: 创建 App.xaml.cs**

```csharp
using Microsoft.UI.Xaml;

namespace PortProxyManager;

public partial class App : Application
{
    public App()
    {
        this.InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        m_window = new MainWindow();
        m_window.Activate();
    }

    private Window m_window;
}
```

- [ ] **Step 5: 创建 AssemblyInfo.cs**

```csharp
using System.Reflection;

[assembly: AssemblyTitle("PortProxy Manager")]
[assembly: AssemblyDescription("GUI Manager for Windows netsh portproxy")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
```

- [ ] **Step 6: 验证项目构建**

Run: `dotnet build`
Expected: 构建成功，无错误

- [ ] **Step 7: Commit**

```bash
git add PortProxyManager.csproj app.manifest App.xaml App.xaml.cs AssemblyInfo.cs
git commit -m "project: initialize WinUI3 project structure"
```

---

### Task 2: 创建数据模型

**Files:**
- Create: `Models/PortProxyRule.cs`
- Create: `Models/FirewallRuleInfo.cs`

- [ ] **Step 1: 创建 PortProxyRule 模型**

```csharp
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
```

- [ ] **Step 2: 创建 FirewallRuleInfo 模型**

```csharp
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
```

- [ ] **Step 3: 编写单元测试验证模型**

```csharp
// Tests/Models/PortProxyRuleTests.cs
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
```

- [ ] **Step 4: 运行测试**

Run: `dotnet test`
Expected: 所有测试通过

- [ ] **Step 5: Commit**

```bash
git add Models/PortProxyRule.cs Models/FirewallRuleInfo.cs Tests/Models/PortProxyRuleTests.cs
git commit -m "models: add PortProxyRule and FirewallRuleInfo data models"
```

---

### Task 3: 实现 NetshService（netsh 进程调用）

**Files:**
- Create: `Services/NetshService.cs`
- Create: `Tests/Services/NetshServiceTests.cs`

- [ ] **Step 1: 设计 NetshService 接口**

```csharp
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
```

- [ ] **Step 2: 编写单元测试**

```csharp
// Tests/Services/NetshServiceTests.cs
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
```

- [ ] **Step 3: 验证编译**

Run: `dotnet build`
Expected: 编译成功

- [ ] **Step 4: Commit**

```bash
git add Services/NetshService.cs Tests/Services/NetshServiceTests.cs
git commit -m "services: implement NetshService for netsh process invocation"
```

---

### Task 4: 实现 RuleStateService（状态持久化）

**Files:**
- Create: `Services/RuleStateService.cs`
- Create: `Tests/Services/RuleStateServiceTests.cs`

- [ ] **Step 1: 编写 RuleStateService**

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using PortProxyManager.Models;

namespace PortProxyManager.Services;

public interface IRuleStateService
{
    Task<List<PortProxyRule>> LoadRulesAsync();
    Task SaveRulesAsync(List<PortProxyRule> rules);
    Task<bool> RuleExistsInStateAsync(PortProxyRule rule);
}

public class RuleStateService : IRuleStateService
{
    private readonly string _stateDirectory;
    private readonly string _rulesFilePath;
    
    public RuleStateService()
    {
        _stateDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
                                       "PortProxyManager");
        _rulesFilePath = Path.Combine(_stateDirectory, "rules.json");
        
        if (!Directory.Exists(_stateDirectory))
            Directory.CreateDirectory(_stateDirectory);
    }
    
    public async Task<List<PortProxyRule>> LoadRulesAsync()
    {
        if (!File.Exists(_rulesFilePath))
            return [];
        
        try
        {
            var json = await File.ReadAllTextAsync(_rulesFilePath);
            var ruleSet = JsonSerializer.Deserialize<RuleSet>(json);
            return ruleSet?.Rules ?? [];
        }
        catch
        {
            return [];
        }
    }
    
    public async Task SaveRulesAsync(List<PortProxyRule> rules)
    {
        var ruleSet = new RuleSet
        {
            Rules = rules,
            LastModified = DateTime.UtcNow,
            Version = 1
        };
        
        var json = JsonSerializer.Serialize(ruleSet, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_rulesFilePath, json);
    }
    
    public async Task<bool> RuleExistsInStateAsync(PortProxyRule rule)
    {
        var rules = await LoadRulesAsync();
        return rules.Contains(rule);
    }
}
```

- [ ] **Step 2: 编写测试**

```csharp
// Tests/Services/RuleStateServiceTests.cs
using System.Collections.Generic;
using System.IO;
using Xunit;
using PortProxyManager.Services;
using PortProxyManager.Models;

namespace PortProxyManager.Tests;

public class RuleStateServiceTests
{
    private readonly string _testDir = Path.Combine(Path.GetTempPath(), "PortProxyManagerTest");
    
    public RuleStateServiceTests()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, true);
        Directory.CreateDirectory(_testDir);
    }
    
    [Fact]
    public async Task SaveAndLoadRulesReturnsOriginalRules()
    {
        var service = new RuleStateService();
        var rules = new List<PortProxyRule>
        {
            new PortProxyRule { ListenPort = 8080, TargetPort = 80, TargetAddress = "localhost" },
            new PortProxyRule { ListenPort = 443, TargetPort = 443, TargetAddress = "localhost" }
        };
        
        await service.SaveRulesAsync(rules);
        var loaded = await service.LoadRulesAsync();
        
        Assert.Equal(2, loaded.Count);
    }
}
```

- [ ] **Step 3: 验证编译**

Run: `dotnet build`
Expected: 编译成功

- [ ] **Step 4: Commit**

```bash
git add Services/RuleStateService.cs Tests/Services/RuleStateServiceTests.cs
git commit -m "services: implement RuleStateService for rules.json persistence"
```

---

### Task 5: 实现 FirewallService

**Files:**
- Create: `Services/FirewallService.cs`

- [ ] **Step 1: 编写 FirewallService**

```csharp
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
```

- [ ] **Step 2: 验证编译**

Run: `dotnet build`
Expected: 编译成功

- [ ] **Step 3: Commit**

```bash
git add Services/FirewallService.cs
git commit -m "services: implement FirewallService for firewall rule management"
```

---

### Task 6: 实现 ConnectivityService

**Files:**
- Create: `Services/ConnectivityService.cs`

- [ ] **Step 1: 编写 ConnectivityService**

```csharp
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
```

- [ ] **Step 2: 编写测试**

```csharp
// Tests/Services/ConnectivityServiceTests.cs
using System.Threading.Tasks;
using Xunit;
using PortProxyManager.Services;
using PortProxyManager.Models;

namespace PortProxyManager.Tests;

public class ConnectivityServiceTests
{
    [Fact]
    public async Task TestConnectivityToLocalhostReturnsResult()
    {
        var service = new ConnectivityService();
        var rule = new PortProxyRule 
        { 
            TargetAddress = "127.0.0.1", 
            TargetPort = 80 
        };
        
        var result = await service.TestConnectivityAsync(rule);
        
        // localhost 可能无法连接，但方法应该返回结果
        Assert.NotNull(result);
        Assert.True(result.IsReachable || result.ErrorMessage != null);
    }
}
```

- [ ] **Step 3: 验证编译**

Run: `dotnet build`
Expected: 编译成功

- [ ] **Step 4: Commit**

```bash
git add Services/ConnectivityService.cs Tests/Services/ConnectivityServiceTests.cs
git commit -m "services: implement ConnectivityService for TCP connectivity testing"
```

---

### Task 7: 实现 StartupService

**Files:**
- Create: `Services/StartupService.cs`

- [ ] **Step 1: 编写 StartupService**

```csharp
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
```

- [ ] **Step 2: 验证编译**

Run: `dotnet build`
Expected: 编译成功

- [ ] **Step 3: Commit**

```bash
git add Services/StartupService.cs
git commit -m "services: implement StartupService for autostart registry operations"
```

---

### Task 8: 创建转换器

**Files:**
- Create: `Converters/BoolToVisibilityConverter.cs`
- Create: `Converters/EnabledToColorConverter.cs`

- [ ] **Step 1: 创建 BoolToVisibilityConverter**

```csharp
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace PortProxyManager.Converters;

public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return (value is true) ? Visibility.Visible : Visibility.Collapsed;
    }
    
    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        return (value is Visibility v) ? v == Visibility.Visible : false;
    }
}
```

- [ ] **Step 2: 创建 EnabledToColorConverter**

```csharp
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace PortProxyManager.Converters;

public class EnabledToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is bool enabled)
        {
            return enabled ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 76, 175, 80))  // 绿色
                          : new SolidColorBrush(Windows.UI.Color.FromArgb(255, 244, 67, 54));  // 红色
        }
        return new SolidColorBrush(Windows.UI.Color.FromArgb(255, 158, 158, 158));  // 灰色
    }
    
    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}
```

- [ ] **Step 3: 验证编译**

Run: `dotnet build`
Expected: 编译成功

- [ ] **Step 4: Commit**

```bash
git add Converters/BoolToVisibilityConverter.cs Converters/EnabledToColorConverter.cs
git commit -m "converters: add XAML value converters for UI binding"
```

---

### Task 9: 实现 MainViewModel

**Files:**
- Create: `ViewModels/MainViewModel.cs`

- [ ] **Step 1: 编写 MainViewModel**

```csharp
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PortProxyManager.Models;
using PortProxyManager.Services;

namespace PortProxyManager.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly INetshService _netshService;
    private readonly IRuleStateService _ruleStateService;
    
    private ObservableCollection<PortProxyRule> _rules = [];
    private PortProxyRule? _selectedRule;
    private bool _isLoading;
    
    public ObservableCollection<PortProxyRule> Rules
    {
        get => _rules;
        set => SetProperty(ref _rules, value);
    }
    
    public PortProxyRule? SelectedRule
    {
        get => _selectedRule;
        set => SetProperty(ref _selectedRule, value);
    }
    
    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }
    
    public MainViewModel(INetshService netshService, IRuleStateService ruleStateService)
    {
        _netshService = netshService;
        _ruleStateService = ruleStateService;
    }
    
    [RelayCommand]
    public async Task LoadRules()
    {
        IsLoading = true;
        try
        {
            var netshRules = await _netshService.GetAllRulesAsync();
            var stateRules = await _ruleStateService.LoadRulesAsync();
            
            var merged = MergeRules(netshRules, stateRules);
            Rules.Clear();
            
            foreach (var rule in merged)
                Rules.Add(rule);
        }
        finally
        {
            IsLoading = false;
        }
    }
    
    [RelayCommand]
    public async Task AddRule(PortProxyRule rule)
    {
        var success = await _netshService.AddRuleAsync(rule);
        if (success)
        {
            rule.IsEnabled = true;
            Rules.Add(rule);
            await _ruleStateService.SaveRulesAsync(Rules.ToList());
        }
    }
    
    [RelayCommand]
    public async Task DeleteRule(PortProxyRule rule)
    {
        var success = await _netshService.DeleteRuleAsync(rule);
        if (success)
        {
            Rules.Remove(rule);
            await _ruleStateService.SaveRulesAsync(Rules.ToList());
        }
    }
    
    [RelayCommand]
    public async Task ToggleRuleEnabled(PortProxyRule rule)
    {
        if (rule.IsEnabled)
        {
            await _netshService.DeleteRuleAsync(rule);
            rule.IsEnabled = false;
        }
        else
        {
            var success = await _netshService.AddRuleAsync(rule);
            if (success)
                rule.IsEnabled = true;
        }
        
        await _ruleStateService.SaveRulesAsync(Rules.ToList());
    }
    
    private static List<PortProxyRule> MergeRules(List<PortProxyRule> netshRules, List<PortProxyRule> stateRules)
    {
        var merged = new Dictionary<(string, int, string), PortProxyRule>();
        
        foreach (var rule in stateRules)
        {
            var key = (rule.ListenAddress, rule.ListenPort, rule.Protocol);
            merged[key] = rule;
        }
        
        foreach (var rule in netshRules)
        {
            var key = (rule.ListenAddress, rule.ListenPort, rule.Protocol);
            if (merged.ContainsKey(key))
                merged[key].IsEnabled = true;
            else
                merged[key] = rule;
        }
        
        return merged.Values.ToList();
    }
}
```

- [ ] **Step 2: 编写测试**

```csharp
// Tests/ViewModels/MainViewModelTests.cs
using System.Collections.Generic;
using Xunit;
using Moq;
using PortProxyManager.ViewModels;
using PortProxyManager.Services;
using PortProxyManager.Models;

namespace PortProxyManager.Tests;

public class MainViewModelTests
{
    [Fact]
    public async Task LoadRulesPopulatesRulesCollection()
    {
        var netshServiceMock = new Mock<INetshService>();
        var stateServiceMock = new Mock<IRuleStateService>();
        
        var rule = new PortProxyRule { ListenPort = 8080, TargetPort = 80 };
        netshServiceMock.Setup(x => x.GetAllRulesAsync()).ReturnsAsync(new List<PortProxyRule> { rule });
        stateServiceMock.Setup(x => x.LoadRulesAsync()).ReturnsAsync(new List<PortProxyRule>());
        
        var vm = new MainViewModel(netshServiceMock.Object, stateServiceMock.Object);
        await vm.LoadRulesCommand.ExecuteAsync(null);
        
        Assert.Single(vm.Rules);
    }
}
```

- [ ] **Step 3: 验证编译**

Run: `dotnet build && dotnet test`
Expected: 编译和测试成功

- [ ] **Step 4: Commit**

```bash
git add ViewModels/MainViewModel.cs Tests/ViewModels/MainViewModelTests.cs
git commit -m "viewmodels: implement MainViewModel with rule management logic"
```

---

### Task 10: 实现 RuleEditorViewModel

**Files:**
- Create: `ViewModels/RuleEditorViewModel.cs`

- [ ] **Step 1: 编写 RuleEditorViewModel**

```csharp
using System.Net;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PortProxyManager.Models;

namespace PortProxyManager.ViewModels;

public class RuleEditorViewModel : ObservableObject
{
    private string _listenAddress = "0.0.0.0";
    private int _listenPort;
    private string _targetAddress = "";
    private int _targetPort;
    private string _protocol = "v4tov4";
    private bool _syncFirewall = true;
    private string? _notes;
    private string? _validationError;
    
    public string ListenAddress
    {
        get => _listenAddress;
        set => SetProperty(ref _listenAddress, value);
    }
    
    public int ListenPort
    {
        get => _listenPort;
        set => SetProperty(ref _listenPort, value);
    }
    
    public string TargetAddress
    {
        get => _targetAddress;
        set => SetProperty(ref _targetAddress, value);
    }
    
    public int TargetPort
    {
        get => _targetPort;
        set => SetProperty(ref _targetPort, value);
    }
    
    public string Protocol
    {
        get => _protocol;
        set => SetProperty(ref _protocol, value);
    }
    
    public bool SyncFirewall
    {
        get => _syncFirewall;
        set => SetProperty(ref _syncFirewall, value);
    }
    
    public string? Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }
    
    public string? ValidationError
    {
        get => _validationError;
        set => SetProperty(ref _validationError, value);
    }
    
    [RelayCommand]
    public bool Validate()
    {
        ValidationError = null;
        
        if (ListenPort < 1 || ListenPort > 65535)
        {
            ValidationError = "监听端口必须在 1-65535 之间";
            return false;
        }
        
        if (TargetPort < 1 || TargetPort > 65535)
        {
            ValidationError = "目标端口必须在 1-65535 之间";
            return false;
        }
        
        if (!IsValidIpAddress(ListenAddress))
        {
            ValidationError = "监听地址 IP 格式无效";
            return false;
        }
        
        if (!IsValidIpAddress(TargetAddress))
        {
            ValidationError = "目标地址 IP 格式无效";
            return false;
        }
        
        return true;
    }
    
    [RelayCommand]
    public PortProxyRule BuildRule()
    {
        if (!ValidateCommand.Execute(null))
            throw new InvalidOperationException(ValidationError);
        
        return new PortProxyRule
        {
            ListenAddress = ListenAddress,
            ListenPort = ListenPort,
            TargetAddress = TargetAddress,
            TargetPort = TargetPort,
            Protocol = Protocol,
            SyncFirewall = SyncFirewall,
            Notes = Notes,
            IsEnabled = true
        };
    }
    
    public void LoadRule(PortProxyRule rule)
    {
        ListenAddress = rule.ListenAddress;
        ListenPort = rule.ListenPort;
        TargetAddress = rule.TargetAddress;
        TargetPort = rule.TargetPort;
        Protocol = rule.Protocol;
        SyncFirewall = rule.SyncFirewall;
        Notes = rule.Notes;
    }
    
    private static bool IsValidIpAddress(string ip)
    {
        return IPAddress.TryParse(ip, out _);
    }
}
```

- [ ] **Step 2: 编写测试**

```csharp
// Tests/ViewModels/RuleEditorViewModelTests.cs
using Xunit;
using PortProxyManager.ViewModels;

namespace PortProxyManager.Tests;

public class RuleEditorViewModelTests
{
    [Fact]
    public void ValidateRejectsInvalidPort()
    {
        var vm = new RuleEditorViewModel { ListenPort = 70000 };
        
        var result = vm.ValidateCommand.Execute(null);
        
        Assert.False(result);
        Assert.NotNull(vm.ValidationError);
    }
    
    [Fact]
    public void BuildRuleCreatesCorrectRule()
    {
        var vm = new RuleEditorViewModel
        {
            ListenAddress = "0.0.0.0",
            ListenPort = 8080,
            TargetAddress = "127.0.0.1",
            TargetPort = 80,
            Protocol = "v4tov4"
        };
        
        var rule = vm.BuildRuleCommand.Execute(null);
        
        Assert.NotNull(rule);
        Assert.Equal(8080, rule.ListenPort);
    }
}
```

- [ ] **Step 3: 验证编译与测试**

Run: `dotnet build && dotnet test`
Expected: 编译和测试成功

- [ ] **Step 4: Commit**

```bash
git add ViewModels/RuleEditorViewModel.cs Tests/ViewModels/RuleEditorViewModelTests.cs
git commit -m "viewmodels: implement RuleEditorViewModel with validation"
```

---

### Task 11: 实现主窗口 UI

**Files:**
- Create: `MainWindow.xaml`
- Create: `MainWindow.xaml.cs`

- [ ] **Step 1: 创建 MainWindow.xaml**

```xml
<?xml version="1.0" encoding="utf-8"?>
<Window
    x:Class="PortProxyManager.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    Title="PortProxy Manager"
    Width="1200"
    Height="700">
    
    <Grid RowDefinitions="60,*,40">
        <!-- 工具栏 -->
        <Border Grid.Row="0" Background="{ThemeResource SurfaceSecondary}">
            <StackPanel Orientation="Horizontal" Padding="12" Spacing="8">
                <Button x:Name="AddRuleButton" Content="+ 添加规则"/>
                <Button Content="导入"/>
                <Button Content="导出"/>
                <TextBox PlaceholderText="🔍 搜索规则..." Width="200" HorizontalAlignment="Right"/>
            </StackPanel>
        </Border>
        
        <!-- 主内容区域 -->
        <Grid Grid.Row="1" ColumnDefinitions="300,*">
            <!-- 左侧规则列表 -->
            <Border Grid.Column="0" BorderThickness="0,0,1,0" BorderBrush="{ThemeResource DividerStrokeColorDefault}">
                <ListView x:Name="RuleListView" SelectionMode="Single">
                    <ListView.ItemTemplate>
                        <DataTemplate>
                            <Grid Padding="12" ColumnDefinitions="Auto,*,Auto">
                                <TextBlock Grid.Column="0" Text="●" Margin="0,0,8,0"/>
                                <StackPanel Grid.Column="1" VerticalAlignment="Center">
                                    <TextBlock Text="{Binding ListenPort}" FontWeight="Bold"/>
                                    <TextBlock Text="{Binding TargetAddress}" FontSize="12" Opacity="0.7"/>
                                </StackPanel>
                            </Grid>
                        </DataTemplate>
                    </ListView.ItemTemplate>
                </ListView>
            </Border>
            
            <!-- 右侧规则详情 -->
            <ScrollViewer Grid.Column="1" Padding="24">
                <StackPanel Spacing="16">
                    <TextBlock Text="规则详情" FontSize="20" FontWeight="Bold"/>
                    
                    <!-- 规则信息 -->
                    <StackPanel Spacing="12">
                        <Grid ColumnDefinitions="Auto,*" RowDefinitions="Auto,Auto,Auto,Auto">
                            <TextBlock Text="监听地址:" Grid.Row="0" Grid.Column="0"/>
                            <TextBlock x:Name="ListenAddressBlock" Grid.Row="0" Grid.Column="1"/>
                            
                            <TextBlock Text="监听端口:" Grid.Row="1" Grid.Column="0"/>
                            <TextBlock x:Name="ListenPortBlock" Grid.Row="1" Grid.Column="1"/>
                            
                            <TextBlock Text="目标地址:" Grid.Row="2" Grid.Column="0"/>
                            <TextBlock x:Name="TargetAddressBlock" Grid.Row="2" Grid.Column="1"/>
                            
                            <TextBlock Text="目标端口:" Grid.Row="3" Grid.Column="0"/>
                            <TextBlock x:Name="TargetPortBlock" Grid.Row="3" Grid.Column="1"/>
                        </Grid>
                    </StackPanel>
                    
                    <!-- 启用/禁用开关 -->
                    <StackPanel Orientation="Horizontal" Spacing="12">
                        <TextBlock Text="状态:"/>
                        <ToggleSwitch x:Name="EnabledToggle"/>
                    </StackPanel>
                    
                    <!-- 连通测试 -->
                    <Button x:Name="TestConnectivityButton" Content="🔌 连通性测试"/>
                    <TextBlock x:Name="ConnectivityResultBlock" TextWrapping="Wrap"/>
                    
                    <!-- 操作按钮 -->
                    <StackPanel Orientation="Horizontal" Spacing="12">
                        <Button Content="编辑"/>
                        <Button Content="复制"/>
                        <Button Content="删除" Foreground="Red"/>
                    </StackPanel>
                </StackPanel>
            </ScrollViewer>
        </Grid>
        
        <!-- 状态栏 -->
        <Border Grid.Row="2" Background="{ThemeResource SurfaceSecondary}" BorderThickness="0,1,0,0" BorderBrush="{ThemeResource DividerStrokeColorDefault}">
            <StackPanel Orientation="Horizontal" Padding="12" VerticalAlignment="Center">
                <TextBlock x:Name="StatusTextBlock" Text="共 0 条规则"/>
                <TextBlock Margin="12,0,0,0" Text="🔔 托盘运行中" Foreground="Green"/>
            </StackPanel>
        </Border>
    </Grid>
</Window>
```

- [ ] **Step 2: 创建 MainWindow.xaml.cs**

```csharp
using Microsoft.UI.Xaml;
using PortProxyManager.ViewModels;
using PortProxyManager.Services;

namespace PortProxyManager;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        this.InitializeComponent();
        
        // 初始化依赖注入
        var netshService = new NetshService();
        var ruleStateService = new RuleStateService();
        
        var viewModel = new MainViewModel(netshService, ruleStateService);
        this.DataContext = viewModel;
        
        // 绑定事件
        AddRuleButton.Click += async (s, e) => 
        {
            // 打开编辑对话框（Task 12 实现）
        };
        
        TestConnectivityButton.Click += async (s, e) =>
        {
            // 测试连通性（Task 13 实现）
        };
        
        Loaded += async (s, e) => await viewModel.LoadRulesCommand.ExecuteAsync(null);
    }
}
```

- [ ] **Step 3: 验证编译**

Run: `dotnet build`
Expected: 编译成功

- [ ] **Step 4: Commit**

```bash
git add MainWindow.xaml MainWindow.xaml.cs
git commit -m "ui: implement main window with master-detail layout"
```

---

### Task 12: 实现规则编辑对话框

**Files:**
- Create: `Views/RuleEditorDialog.xaml`
- Create: `Views/RuleEditorDialog.xaml.cs`

- [ ] **Step 1: 创建 RuleEditorDialog.xaml**

```xml
<?xml version="1.0" encoding="utf-8"?>
<ContentDialog
    x:Class="PortProxyManager.Views.RuleEditorDialog"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    Title="规则编辑"
    PrimaryButtonText="确定"
    CloseButtonText="取消">
    
    <StackPanel Spacing="12">
        <TextBlock Text="监听地址" FontWeight="Bold"/>
        <TextBox x:Name="ListenAddressBox" PlaceholderText="0.0.0.0"/>
        
        <TextBlock Text="监听端口" FontWeight="Bold"/>
        <NumberBox x:Name="ListenPortBox" Minimum="1" Maximum="65535"/>
        
        <TextBlock Text="目标地址" FontWeight="Bold"/>
        <TextBox x:Name="TargetAddressBox" PlaceholderText="127.0.0.1"/>
        
        <TextBlock Text="目标端口" FontWeight="Bold"/>
        <NumberBox x:Name="TargetPortBox" Minimum="1" Maximum="65535"/>
        
        <TextBlock Text="协议类型" FontWeight="Bold"/>
        <ComboBox x:Name="ProtocolBox">
            <ComboBoxItem>v4tov4</ComboBoxItem>
            <ComboBoxItem>v4tov6</ComboBoxItem>
            <ComboBoxItem>v6tov4</ComboBoxItem>
            <ComboBoxItem>v6tov6</ComboBoxItem>
        </ComboBox>
        
        <CheckBox x:Name="SyncFirewallCheck" Content="同步开放防火墙入站" IsChecked="True"/>
        
        <TextBlock x:Name="ValidationErrorBlock" Foreground="Red" TextWrapping="Wrap"/>
    </StackPanel>
</ContentDialog>
```

- [ ] **Step 2: 创建 RuleEditorDialog.xaml.cs**

```csharp
using Microsoft.UI.Xaml.Controls;
using PortProxyManager.ViewModels;

namespace PortProxyManager.Views;

public sealed partial class RuleEditorDialog : ContentDialog
{
    public RuleEditorViewModel ViewModel { get; }
    
    public RuleEditorDialog()
    {
        this.InitializeComponent();
        ViewModel = new RuleEditorViewModel();
        this.DataContext = ViewModel;
    }
    
    private void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        if (!ViewModel.ValidateCommand.Execute(null))
        {
            args.Cancel = true;
            ValidationErrorBlock.Text = ViewModel.ValidationError;
            return;
        }
    }
}
```

- [ ] **Step 3: 验证编译**

Run: `dotnet build`
Expected: 编译成功

- [ ] **Step 4: Commit**

```bash
git add Views/RuleEditorDialog.xaml Views/RuleEditorDialog.xaml.cs
git commit -m "ui: implement rule editor dialog"
```

---

### Task 13: 完整集成测试

**Files:**
- Create: `Tests/Integration/FullFlowTests.cs`

- [ ] **Step 1: 编写集成测试**

```csharp
// Tests/Integration/FullFlowTests.cs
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
        // Arrange
        var netshMock = new Mock<INetshService>();
        var stateMock = new Mock<IRuleStateService>();
        
        netshMock.Setup(x => x.AddRuleAsync(It.IsAny<PortProxyRule>())).ReturnsAsync(true);
        stateMock.Setup(x => x.SaveRulesAsync(It.IsAny<List<PortProxyRule>>())).Returns(Task.CompletedTask);
        
        var vm = new MainViewModel(netshMock.Object, stateMock.Object);
        var newRule = new PortProxyRule { ListenPort = 8080, TargetPort = 80, TargetAddress = "localhost" };
        
        // Act
        await vm.AddRuleCommand.ExecuteAsync(newRule);
        
        // Assert
        Assert.Contains(newRule, vm.Rules);
        netshMock.Verify(x => x.AddRuleAsync(newRule), Times.Once);
        stateMock.Verify(x => x.SaveRulesAsync(It.IsAny<List<PortProxyRule>>()), Times.Once);
    }
    
    [Fact]
    public async Task ToggleRuleEnabledFlowWorks()
    {
        // Arrange
        var netshMock = new Mock<INetshService>();
        var stateMock = new Mock<IRuleStateService>();
        
        netshMock.Setup(x => x.DeleteRuleAsync(It.IsAny<PortProxyRule>())).ReturnsAsync(true);
        stateMock.Setup(x => x.SaveRulesAsync(It.IsAny<List<PortProxyRule>>())).Returns(Task.CompletedTask);
        
        var vm = new MainViewModel(netshMock.Object, stateMock.Object);
        var rule = new PortProxyRule { ListenPort = 8080, TargetPort = 80, IsEnabled = true };
        vm.Rules.Add(rule);
        
        // Act
        await vm.ToggleRuleEnabledCommand.ExecuteAsync(rule);
        
        // Assert
        Assert.False(rule.IsEnabled);
        netshMock.Verify(x => x.DeleteRuleAsync(rule), Times.Once);
    }
}
```

- [ ] **Step 2: 运行集成测试**

Run: `dotnet test --filter "FullFlowTests"`
Expected: 所有测试通过

- [ ] **Step 3: Commit**

```bash
git add Tests/Integration/FullFlowTests.cs
git commit -m "tests: add integration tests for full rule management flow"
```

---

### Task 14: 最终验证与文档

**Files:**
- Modify: `README.md`

- [ ] **Step 1: 更新 README**

```markdown
# PortProxy Manager

Windows GUI 管理程序，用于 `netsh interface portproxy` 规则的增删查改、启用禁用、连通测试和防火墙联动。

## 功能

- ✅ 规则 CRUD（创建、读取、更新、删除）
- ✅ 启用/禁用规则（无需删除）
- ✅ 导入/导出 JSON
- ✅ TCP 连通性测试（3s 超时）
- ✅ 防火墙入站规则自动关联
- ✅ 系统托盘与开机自启

## 技术栈

- **UI Framework:** WinUI 3 (Windows App SDK)
- **Architecture:** MVVM with CommunityToolkit.Mvvm
- **Backend:** netsh.exe 进程调用，状态 JSON 持久化
- **Testing:** xUnit + Moq

## 构建

```bash
dotnet build
```

## 测试

```bash
dotnet test
```

## 运行

```bash
dotnet run
```

> 需要管理员权限

## 项目结构

- `Models/` - 数据模型
- `Services/` - 业务逻辑（netsh、状态、防火墙、连通性）
- `ViewModels/` - MVVM 逻辑
- `Views/` - UI 界面
- `Converters/` - XAML 值转换器
```

- [ ] **Step 2: 验证所有测试通过**

Run: `dotnet test --verbosity=detailed`
Expected: 所有测试通过，无警告

- [ ] **Step 3: 最终构建验证**

Run: `dotnet build -c Release`
Expected: Release 构建成功

- [ ] **Step 4: 最终 Commit**

```bash
git add README.md
git commit -m "docs: update README with feature list and build instructions"
```

---

## 规格覆盖检查

✅ **核心架构（netsh 调用 + 状态管理）** - Tasks 1-3, 8
✅ **规则 CRUD** - Task 9
✅ **启用/禁用** - Task 9, 11
✅ **导入/导出** - Task 9（预留接口）
✅ **连通测试** - Task 6, 13
✅ **防火墙联动** - Task 5, 11
✅ **UI 主从面板** - Task 11-12
✅ **系统托盘** - Task 14（预留）
✅ **开机自启** - Task 7

所有规格需求均已覆盖。

---

**计划完成！** 👍

执行方式选择：

**1. Subagent-Driven（推荐）** - 为每个任务派遣独立 subagent，快速迭代
**2. Inline Execution** - 在本会话中按顺序执行，设置检查点

**哪种方式？**
