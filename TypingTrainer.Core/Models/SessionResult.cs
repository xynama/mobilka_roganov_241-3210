using System.Text.Json.Serialization;

namespace TypingTrainer.Core.Models;

/// <summary>Результат одной завершённой тренировки (элемент stats.json).</summary>
public sealed class SessionResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Date { get; set; } = DateTime.Now;

    /// <summary>Из какой версии приложения пройдена тренировка: «Консоль» или «GUI».</summary>
    public string App { get; set; } = "";

    public string DictionaryName { get; set; } = "";
    public TrainingMode Mode { get; set; }
    public Difficulty Difficulty { get; set; }

    /// <summary>Объём задания: количество слов или секунд (зависит от режима).</summary>
    public int TaskSize { get; set; }

    public double DurationSeconds { get; set; }
    public double Wpm { get; set; }
    public double RawWpm { get; set; }
    public double Accuracy { get; set; }
    public int CorrectChars { get; set; }
    public int IncorrectChars { get; set; }
    public int TotalKeystrokes { get; set; }
    public int ErrorKeystrokes { get; set; }

    /// <summary>Скорость (WPM) по секундам — для графика.</summary>
    public List<double> WpmTimeline { get; set; } = new();

    /// <summary>Символы, на которых были ошибки: символ → количество ошибок.</summary>
    public Dictionary<string, int> ProblemChars { get; set; } = new();

    [JsonIgnore] public string ModeName => Mode.ToRu();
    [JsonIgnore] public string DifficultyName => Difficulty.ToRu();
    [JsonIgnore] public string DateText => Date.ToString("dd.MM.yyyy HH:mm");

    [JsonIgnore]
    public string TaskText => Mode switch
    {
        TrainingMode.Time => $"{TaskSize} с",
        TrainingMode.Text => $"текст, {TaskSize} сл.",
        _ => $"{TaskSize} сл."
    };

    [JsonIgnore] public string ModeAndTask => $"{ModeName} ({TaskText})";
}
