using TypingTrainer.Core;
using TypingTrainer.Core.Models;

namespace TypingTrainer.ConsoleApp;

internal sealed class SettingsMenu
{
    private readonly TrainerData _data;

    public SettingsMenu(TrainerData data) => _data = data;

    public void Run()
    {
        while (true)
        {
            var s = _data.Settings;
            Ui.Header("Настройки");
            Ui.Field("Режим:", s.Mode.ToRu());
            Ui.Field("Количество слов:", s.WordCount.ToString());
            Ui.Field("Длительность:", $"{s.TimeSeconds} с");
            Ui.Field("Сложность:", $"{s.Difficulty.ToRu()} — {s.Difficulty.Description()}");
            Ui.Field("Живая статистика:", s.ShowLiveStats ? "показывать" : "скрывать");
            Ui.Field("Шрифт (GUI):", s.FontSize.ToString());
            Ui.Field("Папка данных:", _data.Paths.Root, ConsoleColor.DarkGray);
            Console.WriteLine();

            int c = Ui.Menu(new[]
            {
                "Режим тренировки",
                "Количество слов (объём)",
                "Длительность для режима «На время»",
                "Сложность",
                "Показ скорости во время набора",
                "Размер шрифта в GUI-версии",
                "Сбросить настройки"
            });

            switch (c)
            {
                case 0: return;
                case 1: s.Mode = AskMode(s.Mode); break;
                case 2: s.WordCount = Ui.ReadInt($"Количество слов ({AppSettings.MinWords}–{AppSettings.MaxWords})", AppSettings.MinWords, AppSettings.MaxWords, s.WordCount); break;
                case 3: s.TimeSeconds = Ui.ReadInt($"Длительность в секундах ({AppSettings.MinSeconds}–{AppSettings.MaxSeconds})", AppSettings.MinSeconds, AppSettings.MaxSeconds, s.TimeSeconds); break;
                case 4: s.Difficulty = AskDifficulty(s.Difficulty); break;
                case 5: s.ShowLiveStats = !s.ShowLiveStats; break;
                case 6: s.FontSize = Ui.ReadInt($"Размер шрифта ({AppSettings.MinFont}–{AppSettings.MaxFont})", AppSettings.MinFont, AppSettings.MaxFont, s.FontSize); break;
                case 7:
                    if (Ui.Confirm("Сбросить все настройки по умолчанию?")) _data.ResetSettings();
                    break;
            }
            _data.SaveSettings();
        }
    }

    /// <summary>Быстрая смена режима/объёма/сложности перед тренировкой.</summary>
    public static void EditTrainingOptions(TrainerData data)
    {
        var s = data.Settings;
        Ui.Header("Параметры тренировки");
        s.Mode = AskMode(s.Mode);
        if (s.Mode == TrainingMode.Time)
            s.TimeSeconds = Ui.ReadInt("Длительность, секунд (15 / 30 / 60 / 120 или своё)", AppSettings.MinSeconds, AppSettings.MaxSeconds, s.TimeSeconds);
        else
            s.WordCount = Ui.ReadInt(s.Mode == TrainingMode.Text ? "Минимальный объём текста, слов" : "Количество слов (10 / 25 / 50 / 100 или своё)",
                AppSettings.MinWords, AppSettings.MaxWords, s.WordCount);
        s.Difficulty = AskDifficulty(s.Difficulty);
        data.SaveSettings();
    }

    private static TrainingMode AskMode(TrainingMode current)
    {
        Console.WriteLine();
        Ui.Line("  Режим тренировки:");
        Ui.Hint("1 — Слова: заданное количество случайных слов");
        Ui.Hint("2 — На время: слова идут без конца, пока не выйдет время");
        Ui.Hint("3 — Текст: связный текст из словаря");
        int v = Ui.ReadInt("Режим", 1, 3, (int)current + 1);
        return (TrainingMode)(v - 1);
    }

    private static Difficulty AskDifficulty(Difficulty current)
    {
        Console.WriteLine();
        Ui.Line("  Сложность:");
        foreach (var d in Enum.GetValues<Difficulty>())
            Ui.Hint($"{(int)d + 1} — {d.ToRu()}: {d.Description()}");
        int v = Ui.ReadInt("Сложность", 1, 3, (int)current + 1);
        return (Difficulty)(v - 1);
    }
}
