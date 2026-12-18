using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TypingTrainer.Core.Storage;

/// <summary>Единые параметры JSON для обеих версий приложения.</summary>
public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        // Кириллица сохраняется как есть, а не в виде А...
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };
}

/// <summary>Расположение файлов данных.</summary>
public sealed class DataPaths
{
    public string Root { get; }
    public string DictionariesDir => Path.Combine(Root, "dictionaries");
    public string StatsFile => Path.Combine(Root, "stats.json");
    public string SettingsFile => Path.Combine(Root, "settings.json");

    public DataPaths(string root) => Root = Path.GetFullPath(root);

    public const string SolutionFile = "TypingTrainer.sln";
    public const string DataFolderName = "Data";

    /// <summary>
    /// По умолчанию — папка Data внутри самого проекта (рядом с TypingTrainer.sln),
    /// поэтому словари, статистика и настройки лежат вместе с проектом и общие для консоли и GUI.
    /// Если решение не найдено (программа скопирована отдельно) — папка Data рядом с exe.
    /// Можно переопределить переменной окружения TYPING_TRAINER_DATA.
    /// </summary>
    public static DataPaths Default()
    {
        var env = Environment.GetEnvironmentVariable("TYPING_TRAINER_DATA");
        if (!string.IsNullOrWhiteSpace(env)) return new DataPaths(env);

        var projectRoot = FindProjectRoot(AppContext.BaseDirectory) ?? FindProjectRoot(Environment.CurrentDirectory);
        return new DataPaths(Path.Combine(projectRoot ?? AppContext.BaseDirectory, DataFolderName));
    }

    /// <summary>Ищет вверх по дереву папку, в которой лежит TypingTrainer.sln.</summary>
    private static string? FindProjectRoot(string start)
    {
        try
        {
            for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                if (File.Exists(Path.Combine(dir.FullName, SolutionFile)))
                    return dir.FullName;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        return null;
    }
}

internal static class FileUtil
{
    public static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

    /// <summary>Запись через временный файл, чтобы при сбое не получить обрезанный JSON.</summary>
    public static void WriteAtomic(string path, string content)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, content, Utf8NoBom);
        File.Move(tmp, path, overwrite: true);
    }

    /// <summary>Переименовывает повреждённый файл, чтобы не потерять его содержимое.</summary>
    public static string Backup(string path)
    {
        var dir = Path.GetDirectoryName(path) ?? ".";
        var name = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        var backup = Path.Combine(dir, $"{name}.broken-{DateTime.Now:yyyyMMdd-HHmmss}{ext}");
        File.Move(path, backup, overwrite: true);
        return backup;
    }
}
