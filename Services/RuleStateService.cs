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
