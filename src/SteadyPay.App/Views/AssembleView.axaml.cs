using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace SteadyPay.App.Views;

public sealed partial class AssembleView : UserControl
{
    public AssembleView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}

