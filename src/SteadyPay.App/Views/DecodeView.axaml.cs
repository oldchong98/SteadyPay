using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace SteadyPay.App.Views;

public sealed partial class DecodeView : UserControl
{
    public DecodeView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}

