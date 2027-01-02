using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hitokoto.App.Localization;
using Hitokoto.Core.Models;

namespace Hitokoto.App.ViewModels;

public partial class HistoryWindowViewModel(
    Func<List<HistoryEntry>> load,
    Action<HistoryEntry> show,
    Func<string, Task> copyText,
    Action<string> openUrl) : ViewModelBase
{
    public ObservableCollection<HistoryEntry> Entries { get; } = [];

    [ObservableProperty]
    private bool favoritesOnly;

    [ObservableProperty]
    private HistoryEntry? selected;

    [ObservableProperty]
    private string message = UiText.Instance.HistoryInitial;

    partial void OnFavoritesOnlyChanged(bool value) => Reload();

    [RelayCommand]
    private void Reload()
    {
        Entries.Clear();
        foreach (var entry in load().Where(e => !FavoritesOnly || e.Favorite))
        {
            Entries.Add(entry);
        }
        Message = Entries.Count == 0
            ? UiText.Instance.HistoryEmpty
            : UiText.Instance.HistoryCount(Entries.Count);
    }

    [RelayCommand]
    private void Show()
    {
        if (Selected is null)
        {
            return;
        }
        show(Selected);
        Message = UiText.Instance.HistoryShown;
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        if (Selected is null)
        {
            return;
        }
        await copyText($"{Selected.Text}\n{Selected.Source}");
        Message = UiText.Instance.StatusCopied;
    }

    [RelayCommand]
    private void OpenPermalink()
    {
        if (Selected is null)
        {
            return;
        }
        var url = string.IsNullOrWhiteSpace(Selected.Uuid)
            ? "https://hitokoto.cn/"
            : SentenceCategories.PermalinkPrefix + Uri.EscapeDataString(Selected.Uuid);
        openUrl(url);
    }

    public void Initialize() => Reload();
}
