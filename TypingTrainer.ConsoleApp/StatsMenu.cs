using TypingTrainer.Core;
using TypingTrainer.Core.Models;
using TypingTrainer.Core.Services;

namespace TypingTrainer.ConsoleApp;

/// <summary>История, рекорды, график прогресса и проблемные символы.</summary>
internal sealed class StatsMenu
{
    private readonly TrainerData _data;

    public StatsMenu(TrainerData data) => _data = data;

    public void Run()
    {
        while (true)
        {
            Ui.Header("Статистика");
            var all = _data.Stats.Load();
            if (_data.Stats.LastWarning != null) Ui.Warn(_data.Stats.LastWarning);
            PrintSummary(all);

            int c = Ui.Menu(new[]
            {
                "График прогресса",
                "История тренировок",
                "Таблица рекордов",
                "Проблемные символы",
                "Очистить статистику"
            });
            switch (c)
            {
                case 0: return;
                case 1: Progress(all); break;
                case 2: History(all); break;
                case 3: Records(all); break;
                case 4: Problems(all); break;
                case 5:
                    if (all.Count == 0) { Ui.Hint("Статистика и так пуста."); Ui.WaitKey(); break; }
                    if (Ui.Confirm($"Удалить все {all.Count} записей статистики?"))
                    {
                        _data.Stats.Clear();
                        Ui.Success("Статистика очищена.");
                        Ui.WaitKey();
                    }
                    break;
            }
        }
    }

    private static void PrintSummary(List<SessionResult> all)
    {
        if (all.Count == 0)
        {
            Ui.Hint("Пока нет ни одной тренировки. Пройдите первую — результаты появятся здесь.");
            Console.WriteLine();
            return;
        }
        var s = StatsAnalyzer.Summarize(all);
        Ui.Field("Тренировок:", s.Count.ToString());
        Ui.Field("Средняя скорость:", $"{s.AverageWpm:0.0} WPM (последние 10: {s.RecentAverageWpm:0.0})");
        Ui.Field("Лучшая скорость:", $"{s.BestWpm:0.0} WPM", Ui.Accent);
        Ui.Field("Средняя точность:", $"{s.AverageAccuracy:0.0} %");
        Ui.Field("Общее время:", s.TotalTime.TotalHours >= 1 ? s.TotalTime.ToString(@"h\ч\ mm\м") : s.TotalTime.ToString(@"m\м\ ss\с"));
        Console.WriteLine();
    }

    private static void Progress(List<SessionResult> all)
    {
        Ui.Header("График прогресса");
        if (all.Count == 0) { Ui.Hint("Нет данных."); Ui.WaitKey(); return; }

        int maxBars = Math.Max(5, (Ui.Width - 14) / 2);
        var last = all.OrderBy(r => r.Date).TakeLast(maxBars).ToList();
        Ui.Hint($"Скорость (WPM) в последних {last.Count} тренировках, слева — старые:");
        Console.WriteLine();
        Ui.BarChart(last.Select(r => r.Wpm).ToList());
        Console.WriteLine();
        Ui.Field("Точность:", Ui.Sparkline(last.Select(r => r.Accuracy).ToList()), ConsoleColor.Cyan);
        Ui.Field("Первая:", $"{last[0].DateText} — {last[0].Wpm:0.0} WPM");
        Ui.Field("Последняя:", $"{last[^1].DateText} — {last[^1].Wpm:0.0} WPM");
        double diff = last[^1].Wpm - last[0].Wpm;
        if (last.Count > 1)
            Ui.Field("Изменение:", (diff >= 0 ? "+" : "") + $"{diff:0.0} WPM", diff >= 0 ? ConsoleColor.Green : ConsoleColor.Red);
        Ui.WaitKey();
    }

    private static void PrintTable(IEnumerable<SessionResult> rows, bool numbered)
    {
        Ui.Line("  " + (numbered ? " # " : "") + "Дата              Где      Словарь              Режим              WPM    Точн.   Время",
            ConsoleColor.DarkGray);
        int i = 1;
        foreach (var r in rows)
        {
            var line = (numbered ? $"{i++,2} " : "") +
                       $"{r.DateText,-17} {Ui.Fit(r.App, 8)} {Ui.Fit(r.DictionaryName, 20)} {Ui.Fit(r.ModeAndTask, 18)} " +
                       $"{r.Wpm,5:0.0}  {r.Accuracy,5:0.0}%  {r.DurationSeconds,5:0}с";
            Ui.Line("  " + line, numbered && i == 2 ? Ui.Accent : ConsoleColor.Gray);
        }
    }

    private static void History(List<SessionResult> all)
    {
        Ui.Header("История тренировок");
        if (all.Count == 0) { Ui.Hint("Нет данных."); Ui.WaitKey(); return; }
        var rows = all.OrderByDescending(r => r.Date).Take(25).ToList();
        PrintTable(rows, numbered: false);
        if (all.Count > rows.Count) Ui.Hint($"Показаны последние {rows.Count} из {all.Count}.");
        Ui.WaitKey();
    }

    private static void Records(List<SessionResult> all)
    {
        Ui.Header("Таблица рекордов");
        int c = Ui.Menu(new[] { "Все режимы", "Слова", "На время", "Текст" });
        if (c == 0) return;
        TrainingMode? mode = c switch { 2 => TrainingMode.Words, 3 => TrainingMode.Time, 4 => TrainingMode.Text, _ => null };

        Ui.Header("Таблица рекордов — " + (mode?.ToRu() ?? "все режимы"));
        var top = StatsAnalyzer.Records(all, mode);
        if (top.Count == 0) Ui.Hint("Рекордов в этом режиме пока нет.");
        else PrintTable(top, numbered: true);
        Ui.WaitKey();
    }

    private static void Problems(List<SessionResult> all)
    {
        Ui.Header("Проблемные символы");
        var top = StatsAnalyzer.ProblemChars(all);
        if (top.Count == 0) { Ui.Hint("Ошибок пока не было — отлично!"); Ui.WaitKey(); return; }
        Ui.Hint("Символы, на которых чаще всего ошибаетесь (за всё время):");
        Console.WriteLine();
        int max = top[0].Value;
        foreach (var kv in top)
        {
            int len = Math.Max(1, (int)Math.Round(30.0 * kv.Value / max));
            Ui.Write($"   {StatsAnalyzer.DisplayChar(kv.Key),-3}", ConsoleColor.White);
            Ui.Write(new string('█', len), ConsoleColor.Red);
            Ui.Line($" {kv.Value}", ConsoleColor.DarkGray);
        }
        Ui.WaitKey();
    }
}
