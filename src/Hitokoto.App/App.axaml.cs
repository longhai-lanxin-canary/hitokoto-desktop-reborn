using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Hitokoto.App.Localization;
using Hitokoto.App.Platform;
using Hitokoto.App.ViewModels;
using Hitokoto.App.Views;
using Hitokoto.Core.Localization;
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
        // Apply the persisted UI language before any view or tray item is built.
        Language.Set(quoteService.Settings.Language);
        var updateChecker = new UpdateChecker(httpClient);
        var desktopIntegration = DesktopIntegrationFactory.Create();
        var wallpaperService = new WallpaperService(
            quoteService,
            WallpaperBackendFactory.Create(),
            new WallpaperAssets(httpClient),
            new WallpaperRenderer(),
            () =>
            {
                var lifetimeNow = ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
                var screen = lifetimeNow?.MainWindow?.Screens?.Primary;
                return screen is null
                    ? (1920, 1080)
                    : ((int)screen.Bounds.Width, (int)screen.Bounds.Height);
            },
            new SettingsStore());

        AutoStartService.Apply(quoteService.Settings.StartWithSystem);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime lifetime)
        {
            _mainViewModel = new MainWindowViewModel(quoteService, desktopIntegration, updateChecker, wallpaperService);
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
                ToolTipText = UiText.Instance.TrayTooltip
            };
            _trayIcon.Menu = BuildTrayMenu();
            _trayIcon.Command = _mainViewModel.OpenSettingsCommand;
            _trayIcon.IsVisible = true;

            // Switching language rebuilds the native menu with the new headers.
            UiText.LanguageChanged += RefreshTray;
            // Runtime light/dark OS switches must refresh the dock Mica attribute
            // and all text brushes; the view model also watches the OS preference.
            ActualThemeVariantChanged += OnSystemThemeVariantChanged;

            // One silent check at startup; failures never surface as errors.
            _ = _mainViewModel.CheckForUpdatesCommand.ExecuteAsync(null);

            lifetime.Exit += (_, _) =>
            {
                UiText.LanguageChanged -= RefreshTray;
                ActualThemeVariantChanged -= OnSystemThemeVariantChanged;
                _mainViewModel.Shutdown();
                (desktopIntegration as IDisposable)?.Dispose();
                _trayIcon.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void OnSystemThemeVariantChanged(object? sender, EventArgs e)
    {
        _mainViewModel?.RefreshSystemTheme();
    }

    private void RefreshTray()
    {
        if (_trayIcon is null || _mainViewModel is null)
        {
            return;
        }
        _trayIcon.ToolTipText = UiText.Instance.TrayTooltip;
        _trayIcon.Menu = BuildTrayMenu();
    }

    private NativeMenu BuildTrayMenu()
    {
        var vm = _mainViewModel!;
        var text = UiText.Instance;
        var menu = new NativeMenu();
        menu.Items.Add(new NativeMenuItem(text.RefreshQuote) { Command = vm.RefreshCommand });
        menu.Items.Add(new NativeMenuItem(text.Copy) { Command = vm.CopyCommand });
        menu.Items.Add(new NativeMenuItem(text.ToggleFavorite) { Command = vm.ToggleFavoriteCommand });
        menu.Items.Add(new NativeMenuItem(text.ViewOnSite) { Command = vm.OpenPermalinkCommand });
        menu.Items.Add(new NativeMenuItem(text.TrayApplyWallpaper) { Command = vm.ApplyWallpaperNowCommand });
        menu.Items.Add(new NativeMenuItem(text.TrayRestoreWallpaper) { Command = vm.RestoreWallpaperCommand });
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(new NativeMenuItem(text.TrayHistory) { Command = vm.OpenHistoryCommand });
        menu.Items.Add(new NativeMenuItem(text.TraySettings) { Command = vm.OpenSettingsCommand });
        menu.Items.Add(new NativeMenuItemSeparator());

        var updateItem = new NativeMenuItem { Command = vm.CheckForUpdatesCommand };
        // NativeMenuItem is not part of the visual tree and has no DataContext,
        // so the binding needs an explicit source.
        updateItem.Bind(NativeMenuItem.HeaderProperty,
            new Avalonia.Data.Binding(nameof(MainWindowViewModel.UpdateMenuText))
            {
                Source = vm,
            });
        menu.Items.Add(updateItem);
        menu.Items.Add(new NativeMenuItem(text.TrayOpenReleases) { Command = vm.OpenReleasesCommand });
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(new NativeMenuItem(text.TrayExit) { Command = vm.ExitCommand });
        return menu;
    }
}
