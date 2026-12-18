using System.Text.Json.Serialization;

namespace TypingTrainer.Core.Models;

/// <summary>
/// Словарь: набор слов (для режимов «Слова» и «На время») и связных текстов (для режима «Текст»).
/// Хранится в отдельном JSON-файле в папке dictionaries.
/// </summary>
public sealed class WordDictionary
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Language { get; set; } = "";
    public List<string> Words { get; set; } = new();
    public List<string> Texts { get; set; } = new();

    /// <summary>Путь к файлу, из которого словарь загружен (не сохраняется в JSON).</summary>
    [JsonIgnore] public string? FilePath { get; set; }

    [JsonIgnore] public bool IsEmpty => Words.Count == 0 && Texts.Count == 0;

    [JsonIgnore]
    public string Summary => $"слов: {Words.Count} · текстов: {Texts.Count}" + (IsEmpty ? " · пуст" : "");

    public WordDictionary Clone() => new()
    {
        Name = Name,
        Description = Description,
        Language = Language,
        Words = new List<string>(Words),
        Texts = new List<string>(Texts),
        FilePath = FilePath
    };

    public override string ToString() => Name;
}
