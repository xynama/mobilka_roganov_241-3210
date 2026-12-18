using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using TypingTrainer.Core.Models;
using TypingTrainer.Core.Services;

namespace TypingTrainer.Core.Storage;

/// <summary>Хранилище словарей: каждый словарь — отдельный JSON-файл в папке dictionaries.</summary>
public sealed class DictionaryRepository
{
    private readonly string _dir;

    public DictionaryRepository(string directory) => _dir = directory;

    public string DirectoryPath => _dir;

    /// <summary>Ошибки последней загрузки (повреждённые файлы пропускаются, а не роняют программу).</summary>
    public List<string> LoadErrors { get; } = new();

    /// <summary>При самом первом запуске создаёт папку и кладёт в неё стандартные словари.</summary>
    public bool EnsureSeeded()
    {
        if (Directory.Exists(_dir)) return false;
        Directory.CreateDirectory(_dir);
        RestoreDefaults();
        return true;
    }

    public List<WordDictionary> GetAll()
    {
        LoadErrors.Clear();
        var result = new List<WordDictionary>();
        if (!Directory.Exists(_dir)) return result;

        foreach (var file in Directory.EnumerateFiles(_dir, "*.json"))
        {
            try
            {
                var d = ReadFile(file);
                d.FilePath = file;
                result.Add(d);
            }
            catch (DictionaryImportException ex)
            {
                LoadErrors.Add($"{Path.GetFileName(file)}: {ex.Message}");
            }
        }
        return result.OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public WordDictionary? Find(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        return GetAll().FirstOrDefault(d => NameEquals(d.Name, name));
    }

    /// <summary>Создаёт или обновляет словарь. При переименовании файл тоже переименовывается.</summary>
    public void Save(WordDictionary d)
    {
        DictionaryValidator.Normalize(d);
        var errors = DictionaryValidator.Validate(d);
        if (errors.Count == 0 && GetAll().Any(o => !SamePath(o.FilePath, d.FilePath) && NameEquals(o.Name, d.Name)))
            errors.Add($"Словарь с названием «{d.Name}» уже существует.");
        if (errors.Count > 0) throw new DictionaryValidationException(errors);

        try
        {
            Directory.CreateDirectory(_dir);
            var newPath = UniquePath(SafeFileName(d.Name), d.FilePath);
            FileUtil.WriteAtomic(newPath, JsonSerializer.Serialize(d, JsonDefaults.Options));
            if (d.FilePath != null && !SamePath(d.FilePath, newPath) && File.Exists(d.FilePath))
                File.Delete(d.FilePath);
            d.FilePath = newPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new TrainerException("Не удалось сохранить словарь: " + ex.Message, ex);
        }
    }

    public void Delete(WordDictionary d)
    {
        if (d.FilePath == null || !File.Exists(d.FilePath))
            throw new TrainerException($"Файл словаря «{d.Name}» не найден — возможно, он уже удалён.");
        try { File.Delete(d.FilePath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new TrainerException("Не удалось удалить словарь: " + ex.Message, ex);
        }
    }

    /// <summary>Импорт словаря из .json (формат приложения или массив слов) или .txt (обычный текст).</summary>
    public WordDictionary Import(string path)
    {
        path = CleanPath(path);
        if (path.Length == 0) throw new DictionaryImportException("Путь к файлу не указан.");
        if (!File.Exists(path)) throw new DictionaryImportException($"Файл не найден: {path}");

        var d = Path.GetExtension(path).Equals(".txt", StringComparison.OrdinalIgnoreCase)
            ? ReadTxt(path)
            : ReadFile(path);

        if (d.IsEmpty)
            throw new DictionaryImportException("В файле нет ни слов, ни текстов — импортировать нечего.");

        d.FilePath = null;
        d.Name = UniqueName(d.Name);
        Save(d);
        return d;
    }

    public void Export(WordDictionary d, string path)
    {
        path = CleanPath(path);
        if (path.Length == 0) throw new TrainerException("Путь для экспорта не указан.");
        try
        {
            var full = Path.GetFullPath(path);
            var dir = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(full, JsonSerializer.Serialize(d, JsonDefaults.Options), FileUtil.Utf8NoBom);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new TrainerException("Не удалось экспортировать словарь: " + ex.Message, ex);
        }
    }

    /// <summary>Восстанавливает стандартные словари, которых нет (существующие не трогает).</summary>
    public int RestoreDefaults()
    {
        var existing = GetAll();
        int added = 0;
        foreach (var seed in SeedData.Load())
        {
            if (existing.Any(e => NameEquals(e.Name, seed.Name))) continue;
            Save(seed);
            added++;
        }
        return added;
    }

    public string UniqueName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) name = "Импортированный словарь";
        var names = GetAll().Select(d => d.Name).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        if (!names.Contains(name)) return name;
        int i = 2;
        while (names.Contains($"{name} ({i})")) i++;
        return $"{name} ({i})";
    }

    public static WordDictionary ReadFile(string path)
    {
        string json;
        try { json = File.ReadAllText(path, Encoding.UTF8); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DictionaryImportException("не удалось прочитать файл: " + ex.Message, ex);
        }
        if (string.IsNullOrWhiteSpace(json)) throw new DictionaryImportException("файл пуст.");

        WordDictionary? d;
        try
        {
            if (json.TrimStart().StartsWith('['))
            {
                // Упрощённый формат: просто массив слов ["кот", "дом", ...]
                var words = JsonSerializer.Deserialize<List<string>>(json, JsonDefaults.Options) ?? new();
                d = new WordDictionary { Words = words };
            }
            else
            {
                d = JsonSerializer.Deserialize<WordDictionary>(json, JsonDefaults.Options);
            }
        }
        catch (JsonException ex)
        {
            var where = ex.LineNumber.HasValue ? $" (строка {ex.LineNumber + 1})" : "";
            throw new DictionaryImportException($"повреждённый или некорректный JSON{where}.", ex);
        }
        if (d == null) throw new DictionaryImportException("файл не содержит словаря.");

        DictionaryValidator.Normalize(d);
        if (string.IsNullOrWhiteSpace(d.Name)) d.Name = Path.GetFileNameWithoutExtension(path);
        return d;
    }

    /// <summary>
    /// .txt: абзацы (разделённые пустой строкой) длиной от 6 слов становятся текстами,
    /// а все уникальные слова — словами словаря.
    /// </summary>
    private static WordDictionary ReadTxt(string path)
    {
        string content;
        try { content = File.ReadAllText(path, Encoding.UTF8); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DictionaryImportException("не удалось прочитать файл: " + ex.Message, ex);
        }

        var paragraphs = Regex.Split(content, @"\r?\n\s*\r?\n")
            .Select(TextNormalizer.Normalize)
            .Where(p => p.Length > 0)
            .ToList();

        var d = new WordDictionary
        {
            Name = Path.GetFileNameWithoutExtension(path),
            Description = "Импортирован из текстового файла",
            Texts = paragraphs.Where(p => TextNormalizer.CountWords(p) >= 6).ToList(),
            Words = paragraphs
                .SelectMany(p => p.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .Select(TextNormalizer.StripPunctuation)
                .Where(w => w.Length > 0)
                .ToList()
        };
        DictionaryValidator.Normalize(d);
        return d;
    }

    public static string SafeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder();
        foreach (var c in name) sb.Append(invalid.Contains(c) || char.IsWhiteSpace(c) ? '_' : c);
        var s = sb.ToString().Trim('.', '_');
        if (s.Length == 0) s = "dictionary";
        return s.Length > 60 ? s[..60] : s;
    }

    private string UniquePath(string baseName, string? currentPath)
    {
        var path = Path.Combine(_dir, baseName + ".json");
        int i = 2;
        while (File.Exists(path) && !SamePath(path, currentPath))
            path = Path.Combine(_dir, $"{baseName}_{i++}.json");
        return path;
    }

    private static string CleanPath(string? path) => (path ?? "").Trim().Trim('"').Trim();

    private static bool NameEquals(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.CurrentCultureIgnoreCase);

    private static bool SamePath(string? a, string? b) =>
        a != null && b != null &&
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
}
