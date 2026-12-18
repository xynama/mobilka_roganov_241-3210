using System.Text;

namespace TypingTrainer.ConsoleApp;

internal sealed class InputClosedException : Exception { }

/// <summary>Вспомогательные методы вывода и безопасного ввода с проверкой.</summary>
internal static class Ui
{
    public const ConsoleColor Accent = ConsoleColor.Yellow;

    public static int Width
    {
        get
        {
            try { return Math.Max(40, Console.WindowWidth); }
            catch { return 80; }
        }
    }

    public static void Header(string title)
    {
        Console.ResetColor();
        Console.Clear();
        Console.CursorVisible = true;
        Write("  ТРЕНАЖЁР НАБОРА ТЕКСТА", Accent);
        Line("  ·  " + title, ConsoleColor.Gray);
        Line("  " + new string('─', Math.Min(Width - 4, 76)), ConsoleColor.DarkGray);
        Console.WriteLine();
    }

    public static void Write(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ResetColor();
    }

    public static void Line(string text = "", ConsoleColor color = ConsoleColor.Gray) => Write(text + Environment.NewLine, color);

    public static void Error(string msg) => Line("  × " + msg, ConsoleColor.Red);
    public static void Success(string msg) => Line("  ✓ " + msg, ConsoleColor.Green);
    public static void Warn(string msg) => Line("  ! " + msg, ConsoleColor.DarkYellow);
    public static void Hint(string msg) => Line("  " + msg, ConsoleColor.DarkGray);

    public static void Field(string label, string value, ConsoleColor valueColor = ConsoleColor.White)
    {
        Write("  " + label.PadRight(18), ConsoleColor.DarkGray);
        Line(value, valueColor);
    }

    public static string ReadLine(string prompt)
    {
        Write("  " + prompt, ConsoleColor.Cyan);
        Console.CursorVisible = true;
        var s = Console.ReadLine();
        if (s == null) throw new InputClosedException();
        return s.Trim();
    }

    public static string ReadRequired(string prompt)
    {
        while (true)
        {
            var s = ReadLine(prompt);
            if (s.Length > 0) return s;
            Error("Значение не может быть пустым. Попробуйте ещё раз.");
        }
    }

    public static int ReadInt(string prompt, int min, int max, int? defaultValue = null)
    {
        while (true)
        {
            var s = ReadLine(defaultValue.HasValue ? $"{prompt} [Enter = {defaultValue}]: " : $"{prompt}: ");
            if (s.Length == 0 && defaultValue.HasValue) return defaultValue.Value;
            if (int.TryParse(s, out var v) && v >= min && v <= max) return v;
            Error($"Нужно целое число от {min} до {max}.");
        }
    }

    /// <summary>Нумерованное меню. Возвращает номер пункта (0 — назад/выход).</summary>
    public static int Menu(IReadOnlyList<string> items, string zeroLabel = "Назад")
    {
        for (int i = 0; i < items.Count; i++)
        {
            Write($"  {i + 1,2}", Accent);
            Line(". " + items[i]);
        }
        Write("   0", ConsoleColor.DarkGray);
        Line(". " + zeroLabel, ConsoleColor.DarkGray);
        Console.WriteLine();
        return ReadInt("Выберите пункт", 0, items.Count);
    }

    public static bool Confirm(string question)
    {
        while (true)
        {
            var s = ReadLine(question + " (д/н): ").ToLowerInvariant();
            if (s is "д" or "да" or "y" or "yes") return true;
            if (s is "н" or "нет" or "n" or "no") return false;
            Error("Ответьте «д» (да) или «н» (нет).");
        }
    }

    /// <summary>Многострочный ввод: заканчивается пустой строкой.</summary>
    public static List<string> ReadLines(string prompt)
    {
        Hint(prompt);
        var list = new List<string>();
        while (true)
        {
            Write("  > ", ConsoleColor.DarkGray);
            var s = Console.ReadLine();
            if (s == null) throw new InputClosedException();
            if (string.IsNullOrWhiteSpace(s)) break;
            list.Add(s.Trim());
        }
        return list;
    }

    public static void WaitKey(string message = "Нажмите любую клавишу, чтобы продолжить...")
    {
        Console.WriteLine();
        Hint(message);
        Console.ReadKey(true);
    }

    public static string Truncate(string s, int max) => s.Length <= max ? s : s[..Math.Max(0, max - 1)] + "…";

    public static string Fit(string s, int width) => Truncate(s, width).PadRight(width);

    /// <summary>Мини-график из символов ▁▂▃▄▅▆▇█.</summary>
    public static string Sparkline(IReadOnlyList<double> values)
    {
        const string bars = "▁▂▃▄▅▆▇█";
        if (values.Count == 0) return "";
        double max = values.Max();
        var sb = new StringBuilder();
        foreach (var v in values)
        {
            int idx = max <= 0 ? 0 : (int)Math.Round(v / max * (bars.Length - 1));
            sb.Append(bars[Math.Clamp(idx, 0, bars.Length - 1)]);
        }
        return sb.ToString();
    }

    /// <summary>Вертикальная столбчатая диаграмма для графика прогресса.</summary>
    public static void BarChart(IReadOnlyList<double> values, int height = 10)
    {
        if (values.Count == 0) return;
        double max = Math.Max(10, Math.Ceiling(values.Max() / 10) * 10);
        for (int row = height; row >= 1; row--)
        {
            double top = max * row / height;
            double half = top - max / height / 2;
            bool label = row == height || row == (height + 1) / 2 || row == 1;
            Write(label ? $"  {top,5:0} ┤" : "        │", ConsoleColor.DarkGray);
            var sb = new StringBuilder();
            foreach (var v in values) sb.Append(v >= top ? "█ " : v >= half ? "▄ " : "  ");
            Line(sb.ToString(), Accent);
        }
        Line("        └" + new string('─', values.Count * 2), ConsoleColor.DarkGray);
    }
}
