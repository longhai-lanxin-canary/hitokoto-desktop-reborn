using Avalonia.Controls;
using Avalonia.Input;
using Hitokoto.App.ViewModels;

namespace Hitokoto.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        // BeginMoveDrag on press is intentional: a frameless widget must always be
        // draggable. Text interaction therefore uses double-tap, not single click.
        PointerPressed += OnPointerPressed;
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // Dock and wallpaper-overlay strips are pinned; only the floating card
        // and the normal window can be dragged.
        if (DataContext is MainWindowViewModel { IsDockMode: true } or MainWindowViewModel { IsWallpaperOverlay: true })
        {
            return;
        }
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginMoveDrag(e);
        }
    }

    private void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.ShowActions = true;
            vm.NotifyPointerOver(true);
        }
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.ShowActions = false;
            vm.NotifyPointerOver(false);
        }
    }

    private void OnSentenceDoubleTapped(object? sender, TappedEventArgs e)
    {
        (DataContext as MainWindowViewModel)?.OpenPermalinkCommand.Execute(null);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Space:
            case Key.Right:
                vm.RefreshCommand.Execute(null);
                break;
            case Key.C:
                vm.CopyCommand.Execute(null);
                break;
            case Key.F:
                vm.ToggleFavoriteCommand.Execute(null);
                break;
            case Key.O:
                vm.OpenPermalinkCommand.Execute(null);
                break;
            case Key.H:
                vm.OpenHistoryCommand.Execute(null);
                break;
            case Key.S:
                vm.OpenSettingsCommand.Execute(null);
                break;
            case Key.W:
                vm.ApplyWallpaperNowCommand.Execute(null);
                break;
            default:
                return;
        }
        e.Handled = true;
    }
}
