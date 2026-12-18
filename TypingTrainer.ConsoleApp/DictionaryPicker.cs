using TypingTrainer.Core;
using TypingTrainer.Core.Models;

namespace TypingTrainer.ConsoleApp;

internal static class DictionaryPicker
{
    public static void PrintList(TrainerData data, List<WordDictionary> list, string? highlight = null)
    {
        foreach (var err in data.Dictionaries.LoadErrors)
            Ui.Warn("Пропущен повреждённый файл " + err);
        if (data.Dictionaries.LoadErrors.Count > 0) Console.WriteLine();

        if (list.Count == 0)
        {
            Ui.Warn("Нет ни одного словаря.");
            return;
        }

        for (int i = 0; i < list.Count; i++)
        {
            var d = list[i];
            bool mark = highlight != null && d.Name == highlight;
            Ui.Write($"  {i + 1,2}. ", Ui.Accent);
            Ui.Write(Ui.Fit(d.Name, 32), mark ? ConsoleColor.Cyan : ConsoleColor.White);
            Ui.Write($" слов: {d.Words.Count,-4} текстов: {d.Texts.Count,-3}", ConsoleColor.DarkGray);
            if (d.IsEmpty) Ui.Write("  (пуст)", ConsoleColor.Red);
            if (mark) Ui.Write("  ← последний", ConsoleColor.DarkCyan);
            Console.WriteLine();
        }
        Console.WriteLine();
    }

    /// <summary>Выбор словаря по номеру. null — пользователь вернулся назад или словарей нет.</summary>
    public static WordDictionary? Pick(TrainerData data, string? preferred = null)
    {
        var list = data.Dictionaries.GetAll();
        PrintList(data, list, preferred);
        if (list.Count == 0)
        {
            Ui.Hint("Создайте словарь или восстановите стандартные в разделе «Словари».");
            Ui.WaitKey();
            return null;
        }

        int idx = list.FindIndex(d => d.Name == preferred);
        int choice = Ui.ReadInt("Номер словаря (0 — назад)", 0, list.Count, idx >= 0 ? idx + 1 : null);
        return choice == 0 ? null : list[choice - 1];
    }
}
