using TypingTrainer.Core.Models;

namespace TypingTrainer.Core.Services;

public sealed record StatsSummary(
    int Count,
    double AverageWpm,
    double BestWpm,
    double AverageAccuracy,
    TimeSpan TotalTime,
    double RecentAverageWpm);

public static class StatsAnalyzer
{
    public static StatsSummary Summarize(IReadOnlyCollection<SessionResult> all)
    {
        if (all.Count == 0) return new StatsSummary(0, 0, 0, 0, TimeSpan.Zero, 0);
        var recent = all.OrderByDescending(r => r.Date).Take(10).ToList();
        return new StatsSummary(
            all.Count,
            Math.Round(all.Average(r => r.Wpm), 1),
            all.Max(r => r.Wpm),
            Math.Round(all.Average(r => r.Accuracy), 1),
            TimeSpan.FromSeconds(all.Sum(r => r.DurationSeconds)),
            Math.Round(recent.Average(r => r.Wpm), 1));
    }

    /// <summary>Таблица рекордов: лучшие результаты по WPM (при равенстве — по точности).</summary>
    public static List<SessionResult> Records(IEnumerable<SessionResult> all, TrainingMode? mode = null, int top = 10) =>
        all.Where(r => mode == null || r.Mode == mode)
           .OrderByDescending(r => r.Wpm)
           .ThenByDescending(r => r.Accuracy)
           .Take(top)
           .ToList();

    /// <summary>Новый рекорд, если результат лучше всех предыдущих в том же режиме.</summary>
    public static bool IsRecord(IEnumerable<SessionResult> previous, SessionResult result)
    {
        var sameMode = previous.Where(p => p.Mode == result.Mode && p.Id != result.Id).ToList();
        return sameMode.Count > 0 && result.Wpm > sameMode.Max(p => p.Wpm);
    }

    public static List<KeyValuePair<string, int>> ProblemChars(IEnumerable<SessionResult> all, int top = 12) =>
        all.SelectMany(r => r.ProblemChars)
           .GroupBy(kv => kv.Key)
           .Select(g => new KeyValuePair<string, int>(g.Key, g.Sum(kv => kv.Value)))
           .OrderByDescending(kv => kv.Value)
           .Take(top)
           .ToList();

    public static List<double> MovingAverage(IReadOnlyList<double> values, int window)
    {
        var result = new List<double>(values.Count);
        double sum = 0;
        for (int i = 0; i < values.Count; i++)
        {
            sum += values[i];
            if (i >= window) sum -= values[i - window];
            result.Add(Math.Round(sum / Math.Min(i + 1, window), 1));
        }
        return result;
    }

    /// <summary>Как показывать символ в списке ошибок (пробел невидим).</summary>
    public static string DisplayChar(string c) => c == " " ? "␣" : c;
}
