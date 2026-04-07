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
