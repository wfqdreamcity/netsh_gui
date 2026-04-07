# PortProxy Manager — 设计文档

**日期**：2026-04-07  
**技术栈**：C# / WinUI 3 (Windows App SDK)  
**目标平台**：Windows 10 1809+  
**分发方式**：开源，MSIX 打包

---

## 一、项目概述

基于 Windows 原生 `netsh interface portproxy` 工具的 GUI 管理程序。目标是让端口转发规则的增删查改、启用禁用、连通测试、防火墙联动操作简单直观，面向开源分发的不特定用户群体。

---

## 二、核心架构

### 技术决策

- **UI 框架**：WinUI 3 (Windows App SDK)，Fluent Design，仅限 Windows
- **底层操作**：纯 `netsh.exe` 进程调用（`Process.Start`），解析文本输出
- **MVVM**：CommunityToolkit.Mvvm
- **管理员权限**：app.manifest 设 `requireAdministrator`，启动时一次 UAC

### 状态管理（关键设计）

netsh portproxy 没有"禁用"概念，规则要么存在要么不存在。应用自维护一份状态文件：

```
%AppData%\PortProxyManager\rules.json
```

该文件记录所有规则（含禁用规则）。启用规则同步到 netsh；禁用规则只存在于 rules.json，不注入 netsh。

**启动时行为**：从 netsh 读取当前规则 → 与 rules.json 合并（以 rules.json 为准，netsh 作校验源）。

**操作映射**：

| 用户操作 | netsh 动作 | rules.json 动作 |
|---------|-----------|----------------|
| 添加规则 | `add` | 写入（IsEnabled=true） |
| 编辑规则 | `delete` + `add` | 更新 |
| 启用规则 | `add` | IsEnabled=true |
| 禁用规则 | `delete` | IsEnabled=false（保留记录） |
| 删除规则 | `delete`（若启用状态）| 移除 |

---

## 三、UI 布局

**主从面板式（Master-Detail）**：

```
┌─────────────────────────────────────────────────────────┐
│ [+ 添加]  [导入]  [导出]                    [🔍 搜索]   │  ← 工具栏
├───────────────┬─────────────────────────────────────────┤
│ 规则列表      │ 规则详情                                  │
│               │                                          │
│ ● :8080→:80  │  监听地址  目标地址                       │
│ ● :443→:443  │  监听端口  目标端口                       │
│ ○ :3389→:... │  协议类型                                 │
│               │  [开关] 启用/禁用                        │
│               │                                          │
│               │  🔌 连通性测试  [测试]                   │
│               │  🛡 防火墙状态                           │
│               │                                          │
│               │  [编辑]  [复制]           [删除]         │
├───────────────┴─────────────────────────────────────────┤
│ 共 3 条  ● 2 启用  ● 1 停用           🔔 托盘运行中     │  ← 状态栏
└─────────────────────────────────────────────────────────┘
```

---

## 四、功能模块

### 4.1 规则 CRUD
- 点击「+ 添加」打开 `RuleEditorDialog`（ContentDialog）
- 字段：监听地址（默认 `0.0.0.0`）、监听端口、目标地址、目标端口、协议（v4tov4 / v4tov6 / v6tov4 / v6tov6）
- 表单校验：端口范围 1-65535，IP 格式验证，端口冲突检测
- 编辑：在详情面板点击「编辑」，复用同一对话框

### 4.2 启用 / 禁用
- 详情面板右上角 ToggleSwitch
- 禁用时左侧列表项变灰，状态徽标变红色「停用」
- 操作结果写入 rules.json 并同步 netsh

### 4.3 导入 / 导出
- 格式：JSON（`PortProxyRule[]`）
- 导入：解析后与现有规则合并，冲突（同监听地址:端口）弹提示由用户选择覆盖或跳过
- 导出：导出全部规则（含禁用），生成带时间戳文件名

### 4.4 连通性测试
- 对目标地址:端口发起 `TcpClient.ConnectAsync`，超时 3 秒
- 结果展示：可达（绿色 + 延迟 ms）或不可达（红色 + 原因）
- 仅测试目标端是否可达，不测试转发链路本身

### 4.5 防火墙联动
- 添加规则时勾选「同步开放防火墙入站」（默认勾选）
- 调用 `netsh advfirewall firewall add rule` 创建对应入站允许规则
- 删除规则时提示是否同步删除防火墙规则
- 详情面板显示防火墙规则当前状态

### 4.6 系统托盘 + 开机自启
- 关闭主窗口时最小化到托盘（不退出进程）
- 托盘右键菜单：显示主窗口 / 退出
- 设置页面提供「开机自启」开关，写入 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
- 托盘图标区分"有规则运行"与"无规则运行"两种状态图标

---

## 五、项目结构

```
PortProxyManager/
├── App.xaml / App.xaml.cs
├── MainWindow.xaml / .cs
├── app.manifest                          # requireAdministrator
│
├── Models/
│   └── PortProxyRule.cs                  # 规则模型（含 IsEnabled）
│
├── Services/
│   ├── NetshService.cs                   # netsh 进程调用与输出解析
│   ├── RuleStateService.cs               # rules.json 状态持久化
│   ├── FirewallService.cs                # netsh advfirewall 封装
│   ├── ConnectivityService.cs            # TcpClient 连通测试
│   └── StartupService.cs                 # 开机自启注册表操作
│
├── ViewModels/
│   ├── MainViewModel.cs                  # 规则列表 + 选中规则
│   └── RuleEditorViewModel.cs            # 对话框表单逻辑
│
├── Views/
│   ├── RuleListView.xaml                 # 左侧列表
│   ├── RuleDetailView.xaml               # 右侧详情
│   └── RuleEditorDialog.xaml             # 添加/编辑对话框
│
├── Converters/                           # XAML 值转换器
└── Assets/                               # 图标资源
```

---

## 六、关键实现细节

| 功能 | 实现方式 |
|------|---------|
| netsh 读取 | `Process.Start("netsh", "interface portproxy show all")` + 正则解析 |
| netsh 写入 | `netsh interface portproxy add/delete v4tov4 ...` |
| 导入/导出 | `System.Text.Json` 序列化 |
| 连通测试 | `TcpClient.ConnectAsync(host, port)` timeout 3s |
| 防火墙 | `netsh advfirewall firewall add/delete rule` |
| 系统托盘 | WinForms `NotifyIcon` + WinUI 3 互操作 |
| 开机自启 | `HKCU\...\Run` 注册表写入 |
| 状态持久化 | `%AppData%\PortProxyManager\rules.json` |

---

## 七、不在范围内（v1）

- UDP 转发（netsh portproxy 只支持 TCP）
- 规则分组 / 标签
- 命令行接口（CLI）
- 多语言国际化
- 自动更新机制
