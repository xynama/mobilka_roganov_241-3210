namespace TypingTrainer.Core;

/// <summary>Базовое исключение приложения: сообщение можно показывать пользователю.</summary>
public class TrainerException : Exception
{
    public TrainerException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Словарь не прошёл проверку (пустое имя, дубликат и т. п.).</summary>
public sealed class DictionaryValidationException : TrainerException
{
    public IReadOnlyList<string> Errors { get; }

    public DictionaryValidationException(IReadOnlyList<string> errors)
        : base(string.Join(Environment.NewLine, errors))
    {
        Errors = errors;
    }
}

/// <summary>Ошибка чтения/импорта файла словаря.</summary>
public sealed class DictionaryImportException : TrainerException
{
    public DictionaryImportException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Невозможно начать тренировку (пустой словарь, нет текстов и т. п.).</summary>
public sealed class TrainingException : TrainerException
{
    public TrainingException(string message) : base(message) { }
}
