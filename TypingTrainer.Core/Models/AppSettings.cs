namespace TypingTrainer.Core.Models;

/// <summary>Настройки, общие для консольной и GUI-версии (settings.json).</summary>
public sealed class AppSettings
{
    public const int MinWords = 5, MaxWords = 500;
    public const int MinSeconds = 5, MaxSeconds = 600;
    public const int MinFont = 14, MaxFont = 48;

    public TrainingMode Mode { get; set; } = TrainingMode.Words;
    public int WordCount { get; set; } = 25;
    public int TimeSeconds { get; set; } = 30;
    public Difficulty Difficulty { get; set; } = Difficulty.Normal;

    /// <summary>Размер шрифта текста тренировки в GUI.</summary>
    public int FontSize { get; set; } = 28;

    /// <summary>Показывать WPM и точность во время набора.</summary>
    public bool ShowLiveStats { get; set; } = true;

    /// <summary>Последний выбранный словарь.</summary>
    public string? LastDictionary { get; set; }

    /// <summary>Объём задания для текущего режима (слова или секунды).</summary>
    public int TaskSize => Mode == TrainingMode.Time ? TimeSeconds : WordCount;

    /// <summary>Приводит значения к допустимым диапазонам (защита от ручной правки файла).</summary>
    public void Normalize()
    {
        if (!Enum.IsDefined(Mode)) Mode = TrainingMode.Words;
        if (!Enum.IsDefined(Difficulty)) Difficulty = Difficulty.Normal;
        WordCount = Math.Clamp(WordCount, MinWords, MaxWords);
        TimeSeconds = Math.Clamp(TimeSeconds, MinSeconds, MaxSeconds);
        FontSize = Math.Clamp(FontSize, MinFont, MaxFont);
    }

    public string Describe() =>
        $"режим: {Mode.ToRu().ToLower()}, " +
        (Mode == TrainingMode.Time ? $"время: {TimeSeconds} с" :
         Mode == TrainingMode.Text ? $"объём: от {WordCount} слов" : $"слов: {WordCount}") +
        $", сложность: {Difficulty.ToRu().ToLower()}";
}
