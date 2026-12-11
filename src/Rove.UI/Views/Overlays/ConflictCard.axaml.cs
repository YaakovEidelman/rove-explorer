using Avalonia.Controls;
using Avalonia.Input;
using Rove.UI.ViewModels;

namespace Rove.UI.Views;

public partial class ConflictCard : UserControl
{
    public ConflictCard()
    {
        InitializeComponent();
    }

    // Clicking the dimmed area outside the card cancels, like Esc.
    private void OnDimPressed(object? sender, PointerPressedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && DataContext is ConflictViewModel vm)
            vm.Cancel();
    }
}
