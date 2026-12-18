using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TypingTrainer.Core;
using TypingTrainer.Core.Engine;
using TypingTrainer.Core.Models;
using TypingTrainer.Core.Services;
using TypingTrainer.Gui.Controls;

namespace TypingTrainer.Gui.Views;

public partial class TrainingView : UserControl
{
    private const int VisibleLines = 3;

    private static readonly int[] WordPresets = { 10, 25, 50, 100 };
    private static readonly int[] TimePresets = { 15, 30, 60, 120 };

    private readonly TrainerData _data = App.Data;
    private readonly Random _rnd = new();
    private readonly DispatcherTimer _timer;

    private TypingSession? _session;
    private WordDictionary? _dict;
    private string? _pendingDictionary;
    private string? _currentText;
    private bool _resultSaved;
    private bool _uiLoading;

    // Параметры, с которыми запущена текущая сессия (на случай смены настроек во время набора).
    private string _sessionDict = "";
    private Difficulty _sessionDifficulty;
    private int _sessionTaskSize;

    public TrainingView()
    {
        InitializeComponent();
        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(50) };
        _timer.Tick += Timer_Tick;
    }

    private AppSettings S => _data.Settings;

    // ───────────────────────── жизненный цикл вкладки ─────────────────────────

    public void OnShown()
    {
        BuildOptionChips();
        ReloadDictionaries();
        EnsureTypingFocus();
    }

    public void OnHidden()
    {
        _session?.Pause();
        UpdateOverlay();
    }

    public void SelectDictionary(string name) => _pendingDictionary = name;

    public void EnsureTypingFocus()
    {
        if (ResultsPanel.Visibility == Visibility.Visible) return;
        Dispatcher.BeginInvoke(() =>
        {
            TypingArea.Focus();
            Keyboard.Focus(TypingArea);
            UpdateOverlay();
        }, DispatcherPriority.Input);
    }

    private void ReloadDictionaries()
    {
        var list = _data.Dictionaries.GetAll();
        var wanted = _pendingDictionary ?? _dict?.Name ?? S.LastDictionary;
        _pendingDictionary = null;
        var selected = list.FirstOrDefault(d => d.Name == wanted) ?? list.FirstOrDefault();

        _uiLoading = true;
        DictCombo.ItemsSource = list;
        DictCombo.SelectedItem = selected;
        _uiLoading = false;

        bool changed = selected?.Name != _dict?.Name;
        _dict = selected;
        if (_dict != null && S.LastDictionary != _dict.Name)
        {
            S.LastDictionary = _dict.Name;
            _data.SaveSettings();
        }

        // Если набор ещё не начат — пересоздаём текст (словарь или настройки могли измениться).
        if (changed || _session == null || _session.State == SessionState.NotStarted)
            NewText();
        else
            RenderAll();
    }

    // ───────────────────────── параметры (чипы) ─────────────────────────

    private void BuildOptionChips()
    {
        _uiLoading = true;
        ModePanel.Children.Clear();
        foreach (var mode in Enum.GetValues<TrainingMode>())
        {
            var m = mode;
            AddChip(ModePanel, "mode", m.ToRu(), S.Mode == m, () =>
            {
                S.Mode = m;
                SaveSettingsAndRestart();
                BuildSizeChips();
            });
        }

        DifficultyPanel.Children.Clear();
        foreach (var diff in Enum.GetValues<Difficulty>())
        {
            var d = diff;
            var chip = AddChip(DifficultyPanel, "diff", d.ToRu(), S.Difficulty == d, () =>
            {
                S.Difficulty = d;
                SaveSettingsAndRestart();
            });
            chip.ToolTip = d.Description();
        }
        BuildSizeChips();
        _uiLoading = false;
    }

    private void BuildSizeChips()
    {
        bool wasLoading = _uiLoading;
        _uiLoading = true;
        SizePanel.Children.Clear();

        bool time = S.Mode == TrainingMode.Time;
        SizeLabel.Text = time ? "Секунд:" : S.Mode == TrainingMode.Text ? "Слов (минимум):" : "Слов:";
        int current = time ? S.TimeSeconds : S.WordCount;
        var values = (time ? TimePresets : WordPresets).Append(current).Distinct().OrderBy(v => v);

        foreach (var value in values)
        {
            var v = value;
            AddChip(SizePanel, "size", v.ToString(), v == current, () =>
            {
                if (S.Mode == TrainingMode.Time) S.TimeSeconds = v; else S.WordCount = v;
                SaveSettingsAndRestart();
            });
        }
        _uiLoading = wasLoading;
    }

    private RadioButton AddChip(Panel panel, string group, string text, bool isChecked, Action onChecked)
    {
        var rb = new RadioButton
        {
            Content = text,
            GroupName = group + "_" + GetHashCode(),
            Style = (Style)FindResource("Chip"),
            IsChecked = isChecked
        };
        rb.Checked += (_, _) => { if (!_uiLoading) onChecked(); };
        panel.Children.Add(rb);
        return rb;
    }

    private void SaveSettingsAndRestart()
    {
        _data.SaveSettings();
        NewText();
    }

    private void DictCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_uiLoading || DictCombo.SelectedItem is not WordDictionary d) return;
        _dict = d;
        S.LastDictionary = d.Name;
        _data.SaveSettings();
        NewText();
    }

    // ───────────────────────── сессия ─────────────────────────

    private void NewText() => StartSession(null);

    private void RestartSame() => StartSession(_currentText);

    private void StartSession(string? text)
    {
        _timer.Stop();
        ShowMessage(null);
        ResultsPanel.Visibility = Visibility.Collapsed;
        TypingPanel.Visibility = Visibility.Visible;
        _session = null;

        if (_dict == null)
        {
            ShowMessage("Нет ни одного словаря. Создайте словарь или восстановите стандартные на вкладке «Словари».");
            RenderAll();
            return;
        }

        try
        {
            text ??= TextGenerator.Generate(_dict, S.Mode, S.Difficulty, S.WordCount, _rnd);
            _currentText = text;
            _session = new TypingSession(text, S.Mode, S.TimeSeconds);
            _resultSaved = false;
            _sessionDict = _dict.Name;
            _sessionDifficulty = S.Difficulty;
            _sessionTaskSize = S.Mode == TrainingMode.Text ? _session.TotalWords : S.TaskSize;
        }
        catch (TrainingException ex)
        {
            ShowMessage(ex.Message);
        }

        RenderAll();
        EnsureTypingFocus();
    }

    private void TogglePause()
    {
        if (_session == null) return;
        if (_session.State == SessionState.Running) _session.Pause();
        else if (_session.State == SessionState.Paused)
        {
            _session.Resume();
            EnsureTypingFocus();
        }
        UpdateOverlay();
        UpdateLive();
    }

    private void Type(char c)
    {
        if (_session == null || _session.State == SessionState.Finished) return;
        if (_session.State == SessionState.Paused) _session.Resume();
        _session.TypeChar(c);
        if (_session.State == SessionState.Running && !_timer.IsEnabled) _timer.Start();
        AfterInput();
    }

    private void AfterInput()
    {
        if (_session == null) return;
        ExtendIfNeeded();
        if (_session.State == SessionState.Finished) { OnFinished(); return; }
        UpdateOverlay();
        RenderText();
        UpdateLive();
    }

    private void ExtendIfNeeded()
    {
        if (_session is { Mode: TrainingMode.Time } s && _dict != null && s.Length - s.Position < 200)
            s.Extend(" " + TextGenerator.GenerateWords(_dict, _sessionDifficulty, 30, _rnd));
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (_session == null) { _timer.Stop(); return; }
        _session.Update();
        if (_session.State == SessionState.Finished) OnFinished();
        else UpdateLive();
    }

    private void OnFinished()
    {
        _timer.Stop();
        if (_session == null || _resultSaved) return;
        _resultSaved = true;

        var result = _session.BuildResult(_sessionDict, _sessionDifficulty, _sessionTaskSize, "GUI");
        bool record = false;
        try
        {
            record = StatsAnalyzer.IsRecord(_data.Stats.Load(), result);
            _data.Stats.Add(result);
        }
        catch (Exception ex)
        {
            ShowMessage("Не удалось сохранить результат: " + ex.Message);
        }
        ShowResults(result, record);
    }

    // ───────────────────────── клавиатура и мышь ─────────────────────────

    private void UserControl_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;

        if (key == Key.Tab) { NewText(); e.Handled = true; return; }
        if (key == Key.R && ctrl) { RestartSame(); e.Handled = true; return; }

        if (ResultsPanel.Visibility == Visibility.Visible)
        {
            if (key == Key.Enter) { NewText(); e.Handled = true; }
            return;
        }

        if (key == Key.Escape) { TogglePause(); e.Handled = true; return; }
        if (!TypingArea.IsKeyboardFocused || _session == null) return;

        if (key == Key.Back)
        {
            if (_session.State == SessionState.Paused) _session.Resume();
            if (ctrl) _session.BackspaceWord(); else _session.Backspace();
            AfterInput();
            e.Handled = true;
        }
        else if (key == Key.Space)
        {
            Type(' ');
            e.Handled = true;
        }
    }

    private void TypingArea_TextInput(object sender, TextCompositionEventArgs e)
    {
        foreach (var c in e.Text)
            if (c != ' ' && !char.IsControl(c)) Type(c);
        e.Handled = true;
    }

    private void TypingArea_MouseDown(object sender, MouseButtonEventArgs e)
    {
        TypingArea.Focus();
        if (_session?.State == SessionState.Paused) _session.Resume();
        UpdateOverlay();
        UpdateLive();
    }

    private void TypingArea_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        _session?.Pause();   // ушли из поля — ставим на паузу, чтобы не «тикало» время
        UpdateOverlay();
        UpdateLive();
    }

    private void TypingArea_SizeChanged(object sender, SizeChangedEventArgs e) => RenderText();

    private void NewText_Click(object sender, RoutedEventArgs e) => NewText();
    private void Restart_Click(object sender, RoutedEventArgs e) => RestartSame();
    private void Pause_Click(object sender, RoutedEventArgs e) => TogglePause();

    // ───────────────────────── отрисовка ─────────────────────────

    private void RenderAll()
    {
        RenderText();
        UpdateLive();
        UpdateOverlay();
    }

    private void RenderText()
    {
        double fontSize = S.FontSize;
        TypingText.FontSize = fontSize;
        TypingText.LineHeight = Math.Round(fontSize * 1.6);
        TypingText.Height = TypingText.LineHeight * VisibleLines;
        TypingText.Inlines.Clear();
        if (_session == null) return;

        double width = TypingArea.ActualWidth > 0 ? TypingArea.ActualWidth : 900;
        int perLine = Math.Max(10, (int)(width / CharWidth(fontSize)) - 1);

        string target = _session.Target;
        var lines = TextLayout.Wrap(target, perLine);
        int pos = _session.Position;
        bool showCaret = _session.State != SessionState.Finished;
        int first = TextLayout.FirstVisibleLine(TextLayout.LineOf(lines, pos), lines.Count, VisibleLines);

        var sb = new StringBuilder();
        for (int li = first; li < Math.Min(lines.Count, first + VisibleLines); li++)
        {
            if (li > first) TypingText.Inlines.Add(new LineBreak());
            var line = lines[li];
            int runKind = -1;
            for (int i = line.Start; i < line.End; i++)
            {
                var state = _session.GetCharState(i);
                char ch = target[i];
                int kind = showCaret && i == pos ? 3 : (int)state;  // 0 — не набрано, 1 — верно, 2 — ошибка, 3 — курсор
                if (state == CharState.Incorrect && ch == ' ') ch = '·';
                if (kind != runKind && sb.Length > 0) AddRun(sb, runKind);
                runKind = kind;
                sb.Append(ch);
            }
            AddRun(sb, runKind);
        }
    }

    private void AddRun(StringBuilder sb, int kind)
    {
        if (sb.Length == 0) return;
        var run = new Run(sb.ToString());
        switch (kind)
        {
            case 0: run.Foreground = Theme.Sub; break;
            case 1: run.Foreground = Theme.Text; break;
            case 2:
                run.Foreground = Theme.Error;
                if (run.Text.Contains('·')) run.Background = Theme.ErrorSoft;
                break;
            case 3:
                run.Foreground = Theme.Text;
                run.Background = Theme.AccentSoft;
                run.TextDecorations = new TextDecorationCollection
                {
                    new TextDecoration(TextDecorationLocation.Underline, new Pen(Theme.Accent, 2), 2,
                        TextDecorationUnit.Pixel, TextDecorationUnit.Pixel)
                };
                break;
        }
        TypingText.Inlines.Add(run);
        sb.Clear();
    }

    private double CharWidth(double fontSize)
    {
        var ft = new FormattedText("ЖMWж", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(TypingText.FontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            fontSize, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        return Math.Max(1, ft.WidthIncludingTrailingWhitespace / 4);
    }

    private void UpdateLive()
    {
        if (_session == null)
        {
            LiveMain.Text = LiveWpm.Text = LiveAcc.Text = "";
            return;
        }

        LiveMain.Text = _session.Mode switch
        {
            TrainingMode.Time => _session.State == SessionState.NotStarted
                ? _session.TimeLimitSeconds.ToString()
                : Math.Ceiling(_session.RemainingSeconds).ToString("0"),
            TrainingMode.Text => $"{_session.ProgressPercent:0}%",
            _ => $"{_session.CompletedWords}/{_session.TotalWords}"
        };

        bool live = S.ShowLiveStats && _session.State is SessionState.Running or SessionState.Paused;
        LiveWpm.Text = live ? $"Скорость: {_session.Wpm:0} WPM" : "";
        LiveAcc.Text = live ? $"Точность: {_session.Accuracy:0}%" : "";
        PauseButton.Content = _session.State == SessionState.Paused ? "Продолжить" : "Пауза";
    }

    private void UpdateOverlay()
    {
        string? text = null;
        if (_session?.State == SessionState.Paused)
            text = "Пауза\nнажмите Esc, кликните сюда или просто продолжайте печатать";
        else if (_session != null && _session.State != SessionState.Finished && !TypingArea.IsKeyboardFocused
                 && ResultsPanel.Visibility != Visibility.Visible)
            text = "Кликните сюда или нажмите любую клавишу, чтобы начать";

        Overlay.Visibility = text == null ? Visibility.Collapsed : Visibility.Visible;
        OverlayText.Text = text ?? "";
    }

    private void ShowMessage(string? message)
    {
        MessageBar.Visibility = message == null ? Visibility.Collapsed : Visibility.Visible;
        MessageText.Text = message ?? "";
    }

    private void ShowResults(SessionResult r, bool record)
    {
        TypingPanel.Visibility = Visibility.Collapsed;
        ResultsPanel.Visibility = Visibility.Visible;

        ResWpm.Text = r.Wpm.ToString("0");
        ResAcc.Text = r.Accuracy.ToString("0") + "%";
        ResRecord.Visibility = record ? Visibility.Visible : Visibility.Collapsed;

        var raw = r.WpmTimeline.ToList();
        ResChart.XLabel = i => (i + 1) + "с";
        ResChart.SetSeries(
            new ChartSeries("wpm", raw, Theme.Accent),
            new ChartSeries("среднее", StatsAnalyzer.MovingAverage(raw, 5), Theme.Sub, 1.5, Dashed: true));

        ResDetails.Children.Clear();
        AddStat("Raw WPM", r.RawWpm.ToString("0.0"));
        AddStat("Символы (верно / с ошибкой)", $"{r.CorrectChars} / {r.IncorrectChars}");
        AddStat("Нажатия (всего / ошибочных)", $"{r.TotalKeystrokes} / {r.ErrorKeystrokes}");
        AddStat("Время", $"{r.DurationSeconds:0.0} с");
        AddStat("Задание", $"{r.ModeAndTask}, {r.DifficultyName.ToLower()}");
        AddStat("Словарь", r.DictionaryName);

        ResProblems.Text = r.ProblemChars.Count == 0
            ? "Ни одной ошибки — отлично!"
            : "Ошибки чаще всего на символах:  " +
              string.Join("   ", r.ProblemChars.Take(10).Select(kv => $"{StatsAnalyzer.DisplayChar(kv.Key)} ×{kv.Value}"));

        // Фокус на всём экране, чтобы работали Tab / Ctrl+R / Enter.
        Focus();
    }

    private void AddStat(string label, string value, string? tooltip = null)
    {
        var text = new TextBlock { Margin = new Thickness(0, 0, 30, 6), ToolTip = tooltip };
        text.Inlines.Add(new Run(label + ": ") { Foreground = Theme.Sub });
        text.Inlines.Add(new Run(value));
        ResDetails.Children.Add(text);
    }
}
