using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TypingTrainer.Gui.Views;

namespace TypingTrainer.Gui;

public partial class MainWindow : Window
{
    private readonly TrainingView _training = new() { Margin = new Thickness(10) };
    private readonly DictionariesView _dictionaries = new() { Margin = new Thickness(10) };
    private readonly StatsView _stats = new() { Margin = new Thickness(10) };
    private readonly SettingsView _settings = new() { Margin = new Thickness(10) };
    private object? _current;

    public MainWindow()
    {
        InitializeComponent();
        TabTraining.Content = _training;
        TabDictionaries.Content = _dictionaries;
        TabStats.Content = _stats;
        TabSettings.Content = _settings;

        _dictionaries.TrainRequested += name =>
        {
            _training.SelectDictionary(name);
            Tabs.SelectedItem = TabTraining;
        };

        Loaded += (_, _) => ShowSelectedTab();
        PreviewKeyDown += MainWindow_PreviewKeyDown;
    }

    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Событие всплывает и от списков внутри вкладок — реагируем только на сами вкладки.
        if (e.Source != Tabs || !IsLoaded) return;
        ShowSelectedTab();
    }

    private void ShowSelectedTab()
    {
        var selected = Tabs.SelectedItem;
        if (selected == _current) return;
        if (_current == TabTraining) _training.OnHidden();
        _current = selected;

        if (selected == TabTraining) _training.OnShown();
        else if (selected == TabDictionaries) _dictionaries.Refresh();
        else if (selected == TabStats) _stats.Refresh();
        else if (selected == TabSettings) _settings.Load();
    }

    /// <summary>Если на вкладке тренировки фокус «потерялся», возвращаем его в поле набора.</summary>
    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Tabs.SelectedItem != TabTraining) return;
        if (Keyboard.FocusedElement is TextBox or ComboBox or ComboBoxItem) return;
        _training.EnsureTypingFocus();
    }
}
