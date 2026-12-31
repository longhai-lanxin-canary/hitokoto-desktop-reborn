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
        var updateChecker = new UpdateChecker(httpClient);
        var desktopIntegration = DesktopIntegrationFactory.Create();

        AutoStartService.Apply(quoteService.Settings.StartWithSystem);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime lifetime)
        {
            _mainViewModel = new MainWindowViewModel(quoteService, desktopIntegration, updateChecker);
            var mainWindow = new MainWindow { DataContext = _mainViewModel };
            lifetime.MainWindow = mainWindow;
            _mainViewModel.Attach(mainWindow);
            // The platform handle (HWND / XID / NSWindow) and the screen list only
            // exist once the window is opened; desktop layer, placement and Mica
            // all depend on it.
            mainWindow.Opened += (_, _) => _mainViewModel.OnWindowOpened();

            _trayIcon = new TrayIcon
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Hitokoto.App/Assets/logo.ico"))),
                ToolTipText = "Hitokoto - 一言"
            };

            var menu = new NativeMenu();
            menu.Items.Add(new NativeMenuItem("换一句") { Command = _mainViewModel.RefreshCommand });
            menu.Items.Add(new NativeMenuItem("复制") { Command = _mainViewModel.CopyCommand });
            menu.Items.Add(new NativeMenuItem("收藏 / 取消收藏") { Command = _mainViewModel.ToggleFavoriteCommand });
            menu.Items.Add(new NativeMenuItem("在官网查看本句") { Command = _mainViewModel.OpenPermalinkCommand });
            menu.Items.Add(new NativeMenuItemSeparator());
            menu.Items.Add(new NativeMenuItem("历史与收藏…") { Command = _mainViewModel.OpenHistoryCommand });
            menu.Items.Add(new NativeMenuItem("设置…") { Command = _mainViewModel.OpenSettingsCommand });
            menu.Items.Add(new NativeMenuItemSeparator());

            var updateItem = new NativeMenuItem { Command = _mainViewModel.CheckForUpdatesCommand };
            // NativeMenuItem is not part of the visual tree and has no DataContext,
            // so the binding needs an explicit source.
            updateItem.Bind(NativeMenuItem.HeaderProperty,
                new Avalonia.Data.Binding(nameof(MainWindowViewModel.UpdateMenuText))
                {
                    Source = _mainViewModel,
                });
            menu.Items.Add(updateItem);
            menu.Items.Add(new NativeMenuItem("打开下载页") { Command = _mainViewModel.OpenReleasesCommand });
            menu.Items.Add(new NativeMenuItemSeparator());
            menu.Items.Add(new NativeMenuItem("退出") { Command = _mainViewModel.ExitCommand });
            _trayIcon.Menu = menu;
            _trayIcon.Command = _mainViewModel.OpenSettingsCommand;
            _trayIcon.IsVisible = true;

            // One silent check at startup; failures never surface as errors.
            _ = _mainViewModel.CheckForUpdatesCommand.ExecuteAsync(null);

            lifetime.Exit += (_, _) =>
            {
                _mainViewModel.Shutdown();
                (desktopIntegration as IDisposable)?.Dispose();
                _trayIcon.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
