using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using TypingTrainer.Core;
using TypingTrainer.Core.Models;

namespace TypingTrainer.Gui.Views;

public partial class SettingsView : UserControl
{
    private sealed record Option<T>(T Value, string Name)
    {
        public override string ToString() => Name;
    }

    private readonly TrainerData _data = App.Data;

    public SettingsView()
    {
        InitializeComponent();
        ModeBox.ItemsSource = Enum.GetValues<TrainingMode>().Select(m => new Option<TrainingMode>(m, m.ToRu())).ToList();
        DifficultyBox.ItemsSource = Enum.GetValues<Difficulty>().Select(d => new Option<Difficulty>(d, d.ToRu())).ToList();
        WordsHint.Text = $"({AppSettings.MinWords}–{AppSettings.MaxWords}):";
        TimeHint.Text = $"({AppSettings.MinSeconds}–{AppSettings.MaxSeconds}):";
        FontSlider.Minimum = AppSettings.MinFont;
        FontSlider.Maximum = AppSettings.MaxFont;
    }

    public void Load()
    {
        var s = _data.Settings;
        ModeBox.SelectedItem = ((List<Option<TrainingMode>>)ModeBox.ItemsSource).First(o => o.Value == s.Mode);
        DifficultyBox.SelectedItem = ((List<Option<Difficulty>>)DifficultyBox.ItemsSource).First(o => o.Value == s.Difficulty);
        WordCountBox.Text = s.WordCount.ToString();
        TimeBox.Text = s.TimeSeconds.ToString();
        FontSlider.Value = s.FontSize;
        LiveStatsBox.IsChecked = s.ShowLiveStats;
        DataPath.Text = _data.Paths.Root;
        StatusText.Text = "";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var errors = new List<string>();
        if (!int.TryParse(WordCountBox.Text.Trim(), out var words) || words < AppSettings.MinWords || words > AppSettings.MaxWords)
            errors.Add($"Количество слов — целое число от {AppSettings.MinWords} до {AppSettings.MaxWords}.");
        if (!int.TryParse(TimeBox.Text.Trim(), out var seconds) || seconds < AppSettings.MinSeconds || seconds > AppSettings.MaxSeconds)
            errors.Add($"Длительность — целое число от {AppSettings.MinSeconds} до {AppSettings.MaxSeconds} секунд.");

        if (errors.Count > 0)
        {
            StatusText.Text = string.Join("\n", errors);
            StatusText.Foreground = Theme.Error;
            return;
        }

        var s = _data.Settings;
        if (ModeBox.SelectedItem is Option<TrainingMode> m) s.Mode = m.Value;
        if (DifficultyBox.SelectedItem is Option<Difficulty> d) s.Difficulty = d.Value;
        s.WordCount = words;
        s.TimeSeconds = seconds;
        s.FontSize = (int)FontSlider.Value;
        s.ShowLiveStats = LiveStatsBox.IsChecked == true;

        try
        {
            _data.SaveSettings();
            StatusText.Text = "Настройки сохранены ✓";
            StatusText.Foreground = Theme.Ok;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось сохранить: " + ex.Message;
            StatusText.Foreground = Theme.Error;
        }
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(Window.GetWindow(this)!, "Сбросить все настройки по умолчанию?", "Настройки",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _data.ResetSettings();
        Load();
        StatusText.Text = "Настройки сброшены";
        StatusText.Foreground = Theme.Sub;
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_data.Paths.Root}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось открыть папку: " + ex.Message;
            StatusText.Foreground = Theme.Error;
        }
    }

    private void FontSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (FontValue == null || FontPreview == null) return;
        FontValue.Text = ((int)e.NewValue).ToString();
        FontPreview.FontSize = e.NewValue;
    }

    private void DifficultyBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DifficultyBox.SelectedItem is Option<Difficulty> d)
            DifficultyHint.Text = d.Value.Description();
    }
}
