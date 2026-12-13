using System.Text.Json;
using Hitokoto.Core.Models;
using Hitokoto.Core.Serialization;

namespace Hitokoto.Core.Services;

public sealed class SettingsStore
{
    private readonly string _directory;
    private readonly string _file;

    public SettingsStore(string? directory = null)
    {
        _directory = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "HitokotoDesktop");
        _file = Path.Combine(_directory, "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_file))
            {
                return new AppSettings();
            }
            var json = File.ReadAllText(_file);
            return (JsonSerializer.Deserialize(json, HitokotoJsonContext.Default.AppSettings)
                    ?? new AppSettings()).Normalize();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(_directory);
        var json = JsonSerializer.Serialize(settings, HitokotoJsonContext.Default.AppSettings);
        File.WriteAllText(_file, json);
    }
}
