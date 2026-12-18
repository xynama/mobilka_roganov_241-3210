using System.Text;

namespace TypingTrainer.Core.Services;

/// <summary>
/// Приводит текст к виду, который можно набрать на обычной клавиатуре:
/// длинные тире → «-», ёлочки и лапки → «"», многоточие → «...», лишние пробелы и переводы строк → один пробел.
/// </summary>
public static class TextNormalizer
{
    private static readonly Dictionary<char, string> Replacements = new()
    {
        ['—'] = "-", ['–'] = "-", ['‒'] = "-", ['−'] = "-",
        ['«'] = "\"", ['»'] = "\"", ['“'] = "\"", ['”'] = "\"", ['„'] = "\"",
        ['‘'] = "'", ['’'] = "'", ['`'] = "'",
        ['…'] = "...",
        [' '] = " ", ['\t'] = " ", ['\r'] = " ", ['\n'] = " "
    };

    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var sb = new StringBuilder(text.Length);
        bool lastSpace = false;
        foreach (var ch in text)
        {
            var replacement = Replacements.TryGetValue(ch, out var r) ? r : null;
            if (replacement == null) Append(ch);
            else foreach (var c in replacement) Append(c);
        }
        return sb.ToString().TrimEnd();

        void Append(char c)
        {
            if (char.IsWhiteSpace(c))
            {
                if (!lastSpace && sb.Length > 0) sb.Append(' ');
                lastSpace = true;
            }
            else if (!char.IsControl(c))
            {
                sb.Append(c);
                lastSpace = false;
            }
        }
    }

    /// <summary>Удаляет знаки препинания по краям слова: «привет,» → «привет».</summary>
    public static string StripPunctuation(string word)
    {
        var chars = word.Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray();
        return new string(chars).Trim('-');
    }

    public static int CountWords(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
}
