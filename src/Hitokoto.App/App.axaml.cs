using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Hitokoto.App.Platform;
using Hitokoto.App.ViewModels;
using Hitokoto.App.Views;
using Hitokoto.Core.Services;

namespace Hitokoto.App;

public partial class App : Application
{
    private TrayIcon? _trayIcon;
    private MainWindowViewModel? _mainViewModel;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        var apiClient = new HitokotoApiClient(httpClient);
        var quoteService = new QuoteService(apiClient, new SettingsStore(), new HistoryStore());
        var desktopIntegration = DesktopIntegrationFactory.Create();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime lifetime)
        {
            _mainViewModel = new MainWindowViewModel(quoteService, desktopIntegration);
            var mainWindow = new MainWindow { DataContext = _mainViewModel };
            lifetime.MainWindow = mainWindow;
            _mainViewModel.Attach(mainWindow);

            _trayIcon = new TrayIcon
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Hitokoto.App/Assets/logo.ico"))),
                ToolTipText = "Hitokoto - 一言"
            };

            var menu = new NativeMenu();
            menu.Items.Add(new NativeMenuItem("刷新") { Command = _mainViewModel.RefreshCommand });
            menu.Items.Add(new NativeMenuItem("复制") { Command = _mainViewModel.CopyCommand });
            menu.Items.Add(new NativeMenuItem("收藏/取消收藏") { Command = _mainViewModel.ToggleFavoriteCommand });
            menu.Items.Add(new NativeMenuItemSeparator());
            menu.Items.Add(new NativeMenuItem("设置…") { Command = _mainViewModel.OpenSettingsCommand });
            menu.Items.Add(new NativeMenuItem("退出") { Command = _mainViewModel.ExitCommand });
            _trayIcon.Menu = menu;
            _trayIcon.Command = _mainViewModel.OpenSettingsCommand;
            _trayIcon.IsVisible = true;

            lifetime.Exit += (_, _) =>
            {
                (desktopIntegration as IDisposable)?.Dispose();
                _trayIcon.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
