using System.Text.Json;
using TypingTrainer.Core.Models;

namespace TypingTrainer.Core.Storage;

/// <summary>История тренировок (stats.json).</summary>
public sealed class StatsRepository
{
    private readonly string _path;

    public StatsRepository(string path) => _path = path;

    /// <summary>Предупреждение последней загрузки (например, файл был повреждён).</summary>
    public string? LastWarning { get; private set; }

    public List<SessionResult> Load()
    {
        LastWarning = null;
        if (!File.Exists(_path)) return new();
        try
        {
            var json = File.ReadAllText(_path);
            if (string.IsNullOrWhiteSpace(json)) return new();
            var list = JsonSerializer.Deserialize<List<SessionResult>>(json, JsonDefaults.Options) ?? new();
            list.RemoveAll(r => r == null);
            foreach (var r in list)
            {
                r.WpmTimeline ??= new();
                r.ProblemChars ??= new();
                r.DictionaryName ??= "";
                r.App ??= "";
            }
            return list;
        }
        catch (JsonException)
        {
            var backup = FileUtil.Backup(_path);
            LastWarning = $"Файл статистики был повреждён и сохранён как «{Path.GetFileName(backup)}». Статистика начата заново.";
            return new();
        }
    }

    public void Add(SessionResult result)
    {
        var list = Load();   // перечитываем: вдруг другая версия программы добавила запись
        list.Add(result);
        Save(list);
    }

    public bool Delete(Guid id)
    {
        var list = Load();
        bool removed = list.RemoveAll(r => r.Id == id) > 0;
        if (removed) Save(list);
        return removed;
    }

    public void Clear() => Save(new List<SessionResult>());

    private void Save(List<SessionResult> list) =>
        FileUtil.WriteAtomic(_path, JsonSerializer.Serialize(list, JsonDefaults.Options));
}
