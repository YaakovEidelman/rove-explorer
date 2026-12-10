using CommunityToolkit.Mvvm.ComponentModel;

namespace Rove.UI.ViewModels;

public partial class PermissionRow : ObservableObject
{
    public PermissionRowKind Kind { get; }

    public string Label { get; }

    [ObservableProperty]
    private string _value;

    [ObservableProperty]
    private bool _isToggle;

    [ObservableProperty]
    private bool _isOn;

    public PermissionRow(PermissionRowKind kind, string label, string value, bool isToggle = false, bool isOn = false)
    {
        Kind = kind;
        Label = label;
        _value = value;
        _isToggle = isToggle;
        _isOn = isOn;
    }
}
