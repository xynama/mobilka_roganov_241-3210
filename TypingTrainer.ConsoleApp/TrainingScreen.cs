using System.Text;
using TypingTrainer.Core;
using TypingTrainer.Core.Engine;
using TypingTrainer.Core.Models;
using TypingTrainer.Core.Services;

namespace TypingTrainer.ConsoleApp;

/// <summary>Экран тренировки: подсветка текста, живая статистика, пауза, результаты.</summary>
internal sealed class TrainingScreen
{
    private enum Outcome { Completed, RestartSame, NewText, Exit }

    private const int InfoRow = 3;
    private const int StatusRow = 5;
    private const int TextRow = 7;
    private const int VisibleLines = 4;
    private const int HintRow = TextRow + VisibleLines + 1;
    private const int Left = 3;

    private readonly TrainerData _data;
    private readonly Random _rnd = new();
    private WordDictionary _dict = null!;

    public TrainingScreen(TrainerData data) => _data = data;

    private AppSettings S => _data.Settings;
    private int TextWidth => Math.Clamp(Ui.Width - Left - 3, 20, 90);

    public void Start()
    {
        Ui.Header("Выбор словаря");
        var dict = DictionaryPicker.Pick(_data, S.LastDictionary);
        if (dict == null) return;
        _dict = dict;
        S.LastDictionary = dict.Name;
        _data.SaveSettings();

        // Экран подтверждения: можно быстро сменить режим перед стартом.
        while (true)
        {
            Ui.Header("Тренировка");
            Ui.Field("Словарь:", $"{_dict.Name} ({_dict.Summary})");
            Ui.Field("Параметры:", S.Describe());
            Console.WriteLine();
            try
            {
                TextGenerator.EnsureCanGenerate(_dict, S.Mode);
            }
            catch (TrainingException ex)
            {
                Ui.Error(ex.Message);
                Console.WriteLine();
            }

            int c = Ui.Menu(new[] { "Начать", "Изменить режим и объём" });
            if (c == 0) return;
            if (c == 2) { SettingsMenu.EditTrainingOptions(_data); continue; }

            try
            {
                TextGenerator.EnsureCanGenerate(_dict, S.Mode);
            }
            catch (TrainingException)
            {
                Ui.Error("Тренировка невозможна с текущими параметрами — измените режим или выберите другой словарь.");
                Ui.WaitKey();
                continue;
            }
            RunLoop();
            return;
        }
    }

    private string Generate() => TextGenerator.Generate(_dict, S.Mode, S.Difficulty, S.WordCount, _rnd);

    private void RunLoop()
    {
        string text = Generate();
        while (true)
        {
            var session = new TypingSession(text, S.Mode, S.TimeSeconds);
            var outcome = RunSession(session);
            Console.CursorVisible = true;
            Console.ResetColor();

            switch (outcome)
            {
                case Outcome.Exit: return;
                case Outcome.RestartSame: continue;
                case Outcome.NewText: text = Generate(); continue;
            }

            // Тренировка завершена — сохраняем и показываем результат.
            int taskSize = S.Mode == TrainingMode.Text ? session.TotalWords : S.TaskSize;
            var result = session.BuildResult(_dict.Name, S.Difficulty, taskSize, "Консоль");
            var previous = _data.Stats.Load();
            bool record = StatsAnalyzer.IsRecord(previous, result);
            string? saveError = null;
            try { _data.Stats.Add(result); }
            catch (Exception ex) { saveError = ex.Message; }

            var next = ShowResult(result, record, saveError);
            if (next == Outcome.Exit) return;
            if (next == Outcome.NewText) text = Generate();
            // RestartSame — тот же текст
        }
    }

    private Outcome RunSession(TypingSession session)
    {
        Console.CursorVisible = false;
        int lastWidth = Ui.Width;
        RenderAll(session);
        var lastStatus = DateTime.MinValue;

        while (true)
        {
            bool dirty = false;
            while (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true);
                bool ctrl = (key.Modifiers & ConsoleModifiers.Control) != 0;
                switch (key.Key)
                {
                    case ConsoleKey.Escape:
                        session.Pause();
                        var o = PauseMenu(session);
                        if (o.HasValue) return o.Value;
                        RenderAll(session);
                        break;
                    case ConsoleKey.Tab:
                        return Outcome.NewText;
                    case ConsoleKey.Backspace:
                        if (ctrl) session.BackspaceWord(); else session.Backspace();
                        dirty = true;
                        break;
                    case ConsoleKey.Enter:
                        break;
                    default:
                        char c = key.KeyChar;
                        if (c != '\0' && !char.IsControl(c))
                        {
                            session.TypeChar(c);
                            dirty = true;
                        }
                        break;
                }
                if (session.State == SessionState.Finished) break;
            }

            session.Update();
            ExtendIfNeeded(session);
            if (session.State == SessionState.Finished) return Outcome.Completed;

            try
            {
                if (Ui.Width != lastWidth)
                {
                    lastWidth = Ui.Width;
                    RenderAll(session);
                }
                else
                {
                    if (dirty) RenderText(session);
                    if (dirty || (DateTime.Now - lastStatus).TotalMilliseconds > 200)
                    {
                        RenderStatus(session);
                        lastStatus = DateTime.Now;
                    }
                }
            }
            catch (ArgumentOutOfRangeException)
            {
                // Окно слишком маленькое — перерисуем при следующем изменении размера.
            }

            if (!dirty) Thread.Sleep(15);
        }
    }

    private void ExtendIfNeeded(TypingSession session)
    {
        if (session.Mode == TrainingMode.Time && session.Length - session.Position < 150)
            session.Extend(" " + TextGenerator.GenerateWords(_dict, S.Difficulty, 30, _rnd));
    }

    private Outcome? PauseMenu(TypingSession session)
    {
        RenderStatus(session);
        WriteAt(Left, HintRow, Ui.Fit("ПАУЗА.  Esc/Enter — продолжить  ·  R — заново этот текст  ·  Tab — новый текст  ·  Q — в меню", TextWidth), ConsoleColor.Black, ConsoleColor.Yellow);
        while (true)
        {
            var k = Console.ReadKey(true);
            switch (k.Key)
            {
                case ConsoleKey.Escape:
                case ConsoleKey.Enter:
                    session.Resume();
                    return null;
                case ConsoleKey.R: return Outcome.RestartSame;
                case ConsoleKey.Tab:
                case ConsoleKey.N: return Outcome.NewText;
                case ConsoleKey.Q: return Outcome.Exit;
            }
        }
    }

    // ───────────────────────── отрисовка ─────────────────────────

    private void RenderAll(TypingSession session)
    {
        Ui.Header("Тренировка");
        try
        {
            WriteAt(Left - 1, InfoRow,
                Ui.Fit($"Словарь: {_dict.Name}  ·  {S.Describe()}", TextWidth + 1), ConsoleColor.DarkGray);
            RenderStatus(session);
            RenderText(session);
            WriteAt(Left, HintRow,
                Ui.Fit("Esc — пауза  ·  Tab — новый текст  ·  Ctrl+Backspace — удалить слово", TextWidth),
                ConsoleColor.DarkGray);
        }
        catch (ArgumentOutOfRangeException) { }
        Console.CursorVisible = false;
    }

    private void RenderStatus(TypingSession session)
    {
        string main = session.Mode switch
        {
            TrainingMode.Time => session.State == SessionState.NotStarted
                ? $"⏱ {session.TimeLimitSeconds} с"
                : $"⏱ {Math.Ceiling(session.RemainingSeconds):0} с",
            TrainingMode.Text => $"{session.ProgressPercent:0}%",
            _ => $"{session.CompletedWords}/{session.TotalWords} слов"
        };

        string rest = session.State switch
        {
            SessionState.NotStarted => "   Начните печатать — таймер запустится с первой клавиши",
            SessionState.Paused => "   ПАУЗА",
            _ when S.ShowLiveStats => $"   WPM {session.Wpm,4:0}   точность {session.Accuracy:0}%   время {session.Elapsed.TotalSeconds:0.0} с",
            _ => ""
        };

        Console.SetCursorPosition(Left, StatusRow);
        Ui.Write(main, Ui.Accent);
        Ui.Write(Ui.Fit(rest, Math.Max(0, TextWidth - main.Length)), ConsoleColor.Gray);
    }

    private void RenderText(TypingSession session)
    {
        int width = TextWidth;
        string target = session.Target;
        var lines = TextLayout.Wrap(target, width);
        int pos = session.Position;
        int first = TextLayout.FirstVisibleLine(TextLayout.LineOf(lines, pos), lines.Count, VisibleLines);

        for (int row = 0; row < VisibleLines; row++)
        {
            Console.SetCursorPosition(Left, TextRow + row);
            int li = first + row;
            if (li >= lines.Count)
            {
                Console.ResetColor();
                Console.Write(new string(' ', width + 1));
                continue;
            }

            var line = lines[li];
            var sb = new StringBuilder();
            (ConsoleColor fg, ConsoleColor bg) current = (ConsoleColor.Gray, ConsoleColor.Black);
            for (int i = line.Start; i < line.End; i++)
            {
                var state = session.GetCharState(i);
                char ch = target[i];
                (ConsoleColor, ConsoleColor) style;
                if (i == pos)
                    style = (ConsoleColor.Black, ConsoleColor.Gray);             // курсор
                else if (state == CharState.Correct)
                    style = (ConsoleColor.White, ConsoleColor.Black);
                else if (state == CharState.Incorrect)
                {
                    style = ch == ' '
                        ? (ConsoleColor.White, ConsoleColor.DarkRed)             // ошибка на пробеле
                        : (ConsoleColor.Red, ConsoleColor.Black);
                    if (ch == ' ') ch = '·';
                }
                else
                    style = (ConsoleColor.DarkGray, ConsoleColor.Black);         // ещё не набрано

                if (style != current && sb.Length > 0)
                {
                    Flush(sb, current);
                }
                current = style;
                sb.Append(ch);
            }
            Flush(sb, current);
            Console.ResetColor();
            Console.Write(new string(' ', Math.Max(0, width + 1 - line.Length)));
        }
    }

    private static void Flush(StringBuilder sb, (ConsoleColor fg, ConsoleColor bg) style)
    {
        if (sb.Length == 0) return;
        Console.ForegroundColor = style.fg;
        Console.BackgroundColor = style.bg;
        Console.Write(sb.ToString());
        sb.Clear();
    }

    private static void WriteAt(int left, int top, string text, ConsoleColor fg, ConsoleColor bg = ConsoleColor.Black)
    {
        Console.SetCursorPosition(left, top);
        Console.ForegroundColor = fg;
        Console.BackgroundColor = bg;
        Console.Write(text);
        Console.ResetColor();
    }

    // ───────────────────────── результат ─────────────────────────

    private Outcome ShowResult(SessionResult r, bool record, string? saveError)
    {
        Ui.Header("Результат");
        if (record) { Ui.Line($"  ★ Новый рекорд в режиме «{r.ModeName}»!", Ui.Accent); Console.WriteLine(); }

        Ui.Field("Скорость:", $"{r.Wpm:0.0} WPM  (≈ {r.Wpm * 5:0} зн/мин)", Ui.Accent);
        Ui.Field("Точность:", $"{r.Accuracy:0.0} %", r.Accuracy >= 95 ? ConsoleColor.Green : r.Accuracy >= 85 ? ConsoleColor.Yellow : ConsoleColor.Red);
        Ui.Field("Raw WPM:", $"{r.RawWpm:0.0}");
        Ui.Field("Символы:", $"{r.CorrectChars} верно / {r.IncorrectChars} с ошибкой");
        Ui.Field("Нажатий:", $"{r.TotalKeystrokes} (ошибочных: {r.ErrorKeystrokes})");
        Ui.Field("Время:", $"{r.DurationSeconds:0.0} с");
        Ui.Field("Задание:", $"{r.ModeAndTask}, {r.DifficultyName.ToLower()}, «{r.DictionaryName}»");
        if (r.WpmTimeline.Count > 1)
            Ui.Field("Динамика WPM:", Ui.Sparkline(r.WpmTimeline.TakeLast(Ui.Width - 24).ToList()), ConsoleColor.Cyan);
        if (r.ProblemChars.Count > 0)
            Ui.Field("Ошибки в:", string.Join("  ", r.ProblemChars.Take(8).Select(kv => $"{StatsAnalyzer.DisplayChar(kv.Key)}×{kv.Value}")), ConsoleColor.Red);

        Console.WriteLine();
        if (saveError != null) Ui.Error("Результат не сохранён: " + saveError);
        else Ui.Success("Результат сохранён в статистику.");

        Console.WriteLine();
        Ui.Hint("R — повторить этот же текст  ·  N или Tab — новый текст  ·  Esc или Q — в главное меню");
        Console.CursorVisible = false;
        while (true)
        {
            var k = Console.ReadKey(true);
            switch (k.Key)
            {
                case ConsoleKey.R: return Outcome.RestartSame;
                case ConsoleKey.N:
                case ConsoleKey.Tab: return Outcome.NewText;
                case ConsoleKey.Escape:
                case ConsoleKey.Q:
                case ConsoleKey.Enter: return Outcome.Exit;
            }
        }
    }
}
