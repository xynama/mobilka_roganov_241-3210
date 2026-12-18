using System.Globalization;
using System.Text;
using TypingTrainer.Core.Models;

namespace TypingTrainer.Core.Services;

/// <summary>Генерирует текст задания из словаря с учётом режима и сложности.</summary>
public static class TextGenerator
{
    /// <summary>Сколько слов генерировать в режиме «На время» сразу (дальше текст дописывается).</summary>
    public const int TimeModeInitialWords = 60;

    private static readonly string[] Punctuation = { ",", ".", "!", "?", ";", ":" };

    public static string Generate(WordDictionary d, TrainingMode mode, Difficulty difficulty, int wordCount, Random rnd)
    {
        EnsureCanGenerate(d, mode);
        return mode switch
        {
            TrainingMode.Text => GenerateText(d, difficulty, wordCount, rnd),
            TrainingMode.Time => GenerateWords(d, difficulty, TimeModeInitialWords, rnd),
            _ => GenerateWords(d, difficulty, wordCount, rnd)
        };
    }

    /// <summary>Проверяет, можно ли по словарю провести тренировку в этом режиме.</summary>
    public static void EnsureCanGenerate(WordDictionary? d, TrainingMode mode)
    {
        if (d == null) throw new TrainingException("Словарь не выбран.");
        if (d.IsEmpty)
            throw new TrainingException($"Словарь «{d.Name}» пуст: добавьте в него слова или тексты.");
        if (mode == TrainingMode.Text && d.Texts.Count == 0)
            throw new TrainingException($"В словаре «{d.Name}» нет текстов. Выберите режим «Слова» или «На время» либо добавьте тексты.");
    }

    public static string GenerateWords(WordDictionary d, Difficulty difficulty, int count, Random rnd)
    {
        var pool = GetWordPool(d, difficulty);
        if (pool.Count == 0) throw new TrainingException($"В словаре «{d.Name}» нет слов для тренировки.");

        var words = new List<string>(count);
        string? prev = null;
        for (int i = 0; i < count; i++)
        {
            string w;
            int guard = 0;
            do w = pool[rnd.Next(pool.Count)];
            while (pool.Count > 1 && w == prev && ++guard < 10);
            prev = w;
            words.Add(difficulty == Difficulty.Hard ? Harden(w, rnd) : w);
        }
        return string.Join(' ', words);
    }

    /// <summary>Слова словаря; если их нет — слова, извлечённые из текстов.</summary>
    public static List<string> GetWordPool(WordDictionary d, Difficulty difficulty)
    {
        IEnumerable<string> source = d.Words.Count > 0
            ? d.Words
            : d.Texts.SelectMany(t => t.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                     .Select(TextNormalizer.StripPunctuation)
                     .Where(w => w.Length > 0);

        var pool = source.Distinct().ToList();
        if (difficulty != Difficulty.Easy) return pool;

        var lower = pool.Select(w => w.ToLower(CultureInfo.CurrentCulture)).Distinct().ToList();
        var shortWords = lower.Where(w => w.Length <= 5).ToList();
        return shortWords.Count >= 5 ? shortWords : lower;
    }

    public static string GenerateText(WordDictionary d, Difficulty difficulty, int minWords, Random rnd)
    {
        var texts = d.Texts;
        var parts = new List<string>();
        int words = 0, start = rnd.Next(texts.Count), i = 0;
        do
        {
            var t = texts[(start + i) % texts.Count];
            parts.Add(t);
            words += TextNormalizer.CountWords(t);
            i++;
        } while (words < minWords && i < texts.Count);

        var result = string.Join(' ', parts);
        if (difficulty == Difficulty.Easy)
        {
            var simple = Simplify(result);
            if (simple.Length > 0) result = simple;
        }
        return result;
    }

    private static string Harden(string w, Random rnd)
    {
        if (rnd.NextDouble() < 0.10) return rnd.Next(0, 2000).ToString(CultureInfo.InvariantCulture);
        if (rnd.NextDouble() < 0.30 && char.IsLetter(w[0]))
            w = char.ToUpper(w[0], CultureInfo.CurrentCulture) + w[1..];
        if (rnd.NextDouble() < 0.25) w += Punctuation[rnd.Next(Punctuation.Length)];
        return w;
    }

    /// <summary>Лёгкий уровень для текстов: нижний регистр, только буквы, цифры и пробелы.</summary>
    private static string Simplify(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text.ToLower(CultureInfo.CurrentCulture))
            if (char.IsLetterOrDigit(c) || c == ' ') sb.Append(c);
        return TextNormalizer.Normalize(sb.ToString());
    }
}
