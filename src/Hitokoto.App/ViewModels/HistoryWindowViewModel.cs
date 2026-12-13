using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
    private string message = "双击条目可回显到挂件";

    partial void OnFavoritesOnlyChanged(bool value) => Reload();

    [RelayCommand]
    private void Reload()
    {
        Entries.Clear();
        foreach (var entry in load().Where(e => !FavoritesOnly || e.Favorite))
        {
            Entries.Add(entry);
        }
        Message = Entries.Count == 0 ? "暂无记录" : $"共 {Entries.Count} 条";
    }

    [RelayCommand]
    private void Show()
    {
        if (Selected is null)
        {
            return;
        }
        show(Selected);
        Message = "已回显到挂件";
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        if (Selected is null)
        {
            return;
        }
        await copyText($"{Selected.Text}\n{Selected.Source}");
        Message = "已复制";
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
