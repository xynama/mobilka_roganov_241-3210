namespace TypingTrainer.Core.Models;

/// <summary>Режим тренировки.</summary>
public enum TrainingMode
{
    /// <summary>Заданное количество случайных слов из словаря.</summary>
    Words,
    /// <summary>Слова идут бесконечно, тренировка ограничена по времени.</summary>
    Time,
    /// <summary>Связный текст из словаря.</summary>
    Text
}

/// <summary>Сложность задания.</summary>
public enum Difficulty
{
    /// <summary>Короткие слова, нижний регистр, без знаков препинания.</summary>
    Easy,
    /// <summary>Слова и тексты как есть.</summary>
    Normal,
    /// <summary>Заглавные буквы, знаки препинания и числа.</summary>
    Hard
}

public static class EnumText
{
    public static string ToRu(this TrainingMode mode) => mode switch
    {
        TrainingMode.Words => "Слова",
        TrainingMode.Time => "На время",
        TrainingMode.Text => "Текст",
        _ => mode.ToString()
    };

    public static string ToRu(this Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => "Лёгкая",
        Difficulty.Normal => "Обычная",
        Difficulty.Hard => "Сложная",
        _ => difficulty.ToString()
    };

    public static string Description(this Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => "короткие слова в нижнем регистре, тексты без знаков препинания",
        Difficulty.Normal => "слова и тексты в том виде, как они записаны в словаре",
        Difficulty.Hard => "случайные заглавные буквы, знаки препинания и числа",
        _ => ""
    };
}
