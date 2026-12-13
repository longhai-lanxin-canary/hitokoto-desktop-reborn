using Avalonia.Controls;
using Avalonia.Input;
using Hitokoto.App.ViewModels;

namespace Hitokoto.App.Views;

public partial class HistoryWindow : Window
{
    public HistoryWindow()
    {
        InitializeComponent();
    }

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        (DataContext as HistoryWindowViewModel)?.ShowCommand.Execute(null);
    }
}
