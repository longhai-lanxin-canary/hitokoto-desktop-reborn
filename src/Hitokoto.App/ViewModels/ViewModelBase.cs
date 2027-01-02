using CommunityToolkit.Mvvm.ComponentModel;
using Hitokoto.App.Localization;

namespace Hitokoto.App.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    /// <summary>Localized UI strings; XAML binds <c>{Binding L.*}</c>.</summary>
    public UiText L => UiText.Instance;
}
