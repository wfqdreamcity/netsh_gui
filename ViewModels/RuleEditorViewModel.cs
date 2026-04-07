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
