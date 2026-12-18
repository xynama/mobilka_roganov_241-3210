using System.Text.Json;
using TypingTrainer.Core.Models;

namespace TypingTrainer.Core.Storage;

/// <summary>Настройки (settings.json).</summary>
public sealed class SettingsRepository
{
    private readonly string _path;

    public SettingsRepository(string path) => _path = path;

    public string? LastWarning { get; private set; }

    public AppSettings Load()
    {
        LastWarning = null;
        AppSettings settings = new();
        if (File.Exists(_path))
        {
            try
            {
                var json = File.ReadAllText(_path);
                if (!string.IsNullOrWhiteSpace(json))
                    settings = JsonSerializer.Deserialize<AppSettings>(json, JsonDefaults.Options) ?? new();
            }
            catch (JsonException)
            {
                var backup = FileUtil.Backup(_path);
                LastWarning = $"Файл настроек был повреждён (сохранён как «{Path.GetFileName(backup)}»). Загружены настройки по умолчанию.";
                settings = new();
            }
        }
        settings.Normalize();
        return settings;
    }

    public void Save(AppSettings settings)
    {
        settings.Normalize();
        FileUtil.WriteAtomic(_path, JsonSerializer.Serialize(settings, JsonDefaults.Options));
    }
}
