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
