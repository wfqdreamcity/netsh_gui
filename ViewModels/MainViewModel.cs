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
