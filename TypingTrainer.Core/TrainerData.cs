using TypingTrainer.Core.Models;
using TypingTrainer.Core.Storage;

namespace TypingTrainer.Core;

/// <summary>Точка доступа ко всем данным приложения. Используется и консолью, и GUI.</summary>
public sealed class TrainerData
{
    public DataPaths Paths { get; }
    public DictionaryRepository Dictionaries { get; }
    public StatsRepository Stats { get; }
    public SettingsRepository SettingsStore { get; }
    public AppSettings Settings { get; private set; } = new();

    /// <summary>Сообщения, которые стоит показать пользователю после запуска.</summary>
    public List<string> StartupMessages { get; } = new();

    private TrainerData(DataPaths paths)
    {
        Paths = paths;
        Dictionaries = new DictionaryRepository(paths.DictionariesDir);
        Stats = new StatsRepository(paths.StatsFile);
        SettingsStore = new SettingsRepository(paths.SettingsFile);
    }

    public static TrainerData Open(DataPaths? paths = null)
    {
        paths ??= DataPaths.Default();
        Directory.CreateDirectory(paths.Root);
        var data = new TrainerData(paths);

        if (data.Dictionaries.EnsureSeeded())
            data.StartupMessages.Add($"Первый запуск: стандартные словари созданы в папке {paths.DictionariesDir}");

        data.Settings = data.SettingsStore.Load();
        if (data.SettingsStore.LastWarning != null) data.StartupMessages.Add(data.SettingsStore.LastWarning);

        data.Stats.Load();
        if (data.Stats.LastWarning != null) data.StartupMessages.Add(data.Stats.LastWarning);

        return data;
    }

    public void SaveSettings() => SettingsStore.Save(Settings);

    public void ResetSettings()
    {
        var last = Settings.LastDictionary;
        Settings = new AppSettings { LastDictionary = last };
        SaveSettings();
    }
}
