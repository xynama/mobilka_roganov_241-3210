using System.Windows;
using System.Windows.Controls;
using TypingTrainer.Core;
using TypingTrainer.Core.Models;
using TypingTrainer.Core.Services;
using TypingTrainer.Gui.Controls;

namespace TypingTrainer.Gui.Views;

public partial class StatsView : UserControl
{
    private readonly TrainerData _data = App.Data;
    private List<SessionResult> _all = new();
    private TrainingMode? _recordMode;

    public StatsView()
    {
        InitializeComponent();
        BuildRecordFilter();
    }

    public void Refresh()
    {
        _all = _data.Stats.Load();
        Warning.Text = _data.Stats.LastWarning ?? "";
        Warning.Visibility = _data.Stats.LastWarning == null ? Visibility.Collapsed : Visibility.Visible;

        BuildCards();
        BuildChart();
        BuildRecords();
        BuildProblems();

        HistoryGrid.ItemsSource = _all.OrderByDescending(r => r.Date).ToList();
        HistoryEmpty.Visibility = _all.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        HistoryGrid.Visibility = _all.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void BuildCards()
    {
        var s = StatsAnalyzer.Summarize(_all);
        Cards.Children.Clear();
        AddCard("Тренировок", s.Count.ToString());
        AddCard("Средняя скорость", s.AverageWpm.ToString("0.0") + " WPM");
        AddCard("Лучшая скорость", s.BestWpm.ToString("0.0") + " WPM");
        AddCard("За последние 10", s.RecentAverageWpm.ToString("0.0") + " WPM");
        AddCard("Средняя точность", s.AverageAccuracy.ToString("0.0") + "%");
        AddCard("Общее время", s.TotalTime.TotalHours >= 1
            ? $"{(int)s.TotalTime.TotalHours} ч {s.TotalTime.Minutes} мин"
            : $"{s.TotalTime.Minutes} мин {s.TotalTime.Seconds} с");
    }

    private void AddCard(string label, string value)
    {
        var text = new TextBlock { Margin = new Thickness(0, 0, 30, 4) };
        text.Inlines.Add(new System.Windows.Documents.Run(label + ": ") { Foreground = Theme.Sub });
        text.Inlines.Add(new System.Windows.Documents.Run(value) { FontWeight = FontWeights.SemiBold });
        Cards.Children.Add(text);
    }

    private void BuildChart()
    {
        var last = _all.OrderBy(r => r.Date).TakeLast(50).ToList();
        ChartTitle.Text = last.Count == 0 ? "Прогресс" : $"Прогресс — последние {last.Count} тренировок";
        var wpm = last.Select(r => r.Wpm).ToList();
        ProgressChart.EmptyText = "Нет данных — пройдите несколько тренировок";
        ProgressChart.XLabel = i => i < last.Count ? last[i].Date.ToString("dd.MM") : "";
        ProgressChart.SetSeries(
            new ChartSeries("wpm", wpm, Theme.Accent),
            new ChartSeries("среднее за 5", StatsAnalyzer.MovingAverage(wpm, 5), Theme.Info, 1.8, Dashed: true),
            new ChartSeries("точность %", last.Select(r => r.Accuracy).ToList(), Theme.Sub, 1.5));
    }

    private void BuildRecordFilter()
    {
        RecordFilter.Children.Clear();
        AddFilterChip("Все режимы", null, true);
        foreach (var m in Enum.GetValues<TrainingMode>()) AddFilterChip(m.ToRu(), m, false);
    }

    private void AddFilterChip(string text, TrainingMode? mode, bool isChecked)
    {
        var rb = new RadioButton
        {
            Content = text,
            GroupName = "records",
            Style = (Style)FindResource("Chip"),
            IsChecked = isChecked
        };
        rb.Checked += (_, _) => { _recordMode = mode; BuildRecords(); };
        RecordFilter.Children.Add(rb);
    }

    private void BuildRecords()
    {
        var top = StatsAnalyzer.Records(_all, _recordMode).Select((r, i) => new
        {
            Rank = i + 1,
            r.Wpm,
            r.Accuracy,
            Mode = r.ModeAndTask,
            Dictionary = r.DictionaryName,
            Date = r.DateText
        }).ToList();
        RecordsGrid.ItemsSource = top;
        RecordsEmpty.Visibility = top.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        RecordsGrid.Visibility = top.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void BuildProblems()
    {
        ProblemPanel.Children.Clear();
        var top = StatsAnalyzer.ProblemChars(_all, 16);
        if (top.Count == 0)
        {
            ProblemPanel.Children.Add(new TextBlock { Text = "Ошибок пока нет.", Foreground = Theme.Sub });
            return;
        }
        foreach (var kv in top)
        {
            ProblemPanel.Children.Add(new TextBlock
            {
                Text = $"«{StatsAnalyzer.DisplayChar(kv.Key)}» — {kv.Value}",
                Width = 90,
                Margin = new Thickness(0, 0, 8, 4)
            });
        }
    }

    private void DeleteRecord_Click(object sender, RoutedEventArgs e)
    {
        if (HistoryGrid.SelectedItem is not SessionResult r)
        {
            MessageBox.Show(Window.GetWindow(this)!, "Выберите запись в таблице «История тренировок».", "Статистика",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show(Window.GetWindow(this)!, $"Удалить запись от {r.DateText} ({r.Wpm:0.0} WPM)?", "Статистика",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _data.Stats.Delete(r.Id);
        Refresh();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (_all.Count == 0) return;
        if (MessageBox.Show(Window.GetWindow(this)!, $"Удалить всю статистику ({_all.Count} записей)? Это нельзя отменить.",
                "Статистика", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        _data.Stats.Clear();
        Refresh();
    }
}
