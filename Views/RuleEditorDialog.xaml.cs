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
