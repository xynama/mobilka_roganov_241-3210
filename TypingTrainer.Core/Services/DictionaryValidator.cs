using TypingTrainer.Core.Models;

namespace TypingTrainer.Core.Services;

public static class DictionaryValidator
{
    public const int MaxNameLength = 60;
    public const int MaxWordLength = 40;

    public static void Normalize(WordDictionary d)
    {
        d.Name = TextNormalizer.Normalize(d.Name);
        d.Description = (d.Description ?? "").Trim();
        d.Language = (d.Language ?? "").Trim();

        d.Words = (d.Words ?? new List<string>())
            .Where(w => w != null)
            .SelectMany(w => TextNormalizer.Normalize(w).Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        d.Texts = (d.Texts ?? new List<string>())
            .Where(t => t != null)
            .Select(TextNormalizer.Normalize)
            .Where(t => t.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public static List<string> Validate(WordDictionary d)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(d.Name))
            errors.Add("Название словаря не может быть пустым.");
        else if (d.Name.Length > MaxNameLength)
            errors.Add($"Название слишком длинное: {d.Name.Length} символов (максимум {MaxNameLength}).");

        var longWords = d.Words.Where(w => w.Length > MaxWordLength).Take(3).ToList();
        if (longWords.Count > 0)
            errors.Add($"Слишком длинные слова (больше {MaxWordLength} символов): " +
                       string.Join(", ", longWords.Select(w => w[..20] + "…")));
        return errors;
    }
}
