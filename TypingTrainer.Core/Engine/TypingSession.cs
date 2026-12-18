using System.Diagnostics;
using System.Text;
using TypingTrainer.Core.Models;

namespace TypingTrainer.Core.Engine;

public enum SessionState { NotStarted, Running, Paused, Finished }

public enum CharState { Untyped, Correct, Incorrect }

public sealed class TypingSession
{
    private string _target;
    private readonly StringBuilder _input = new();
    private readonly Stopwatch _stopwatch = new();
    private readonly List<double> _timeline = new();
    private readonly Dictionary<char, int> _mistakes = new();
    private int _sampledSeconds;

    public TypingSession(string target, TrainingMode mode, int timeLimitSeconds = 0)
    {
        if (string.IsNullOrWhiteSpace(target))
            throw new TrainingException("Текст задания пуст.");
        _target = target;
        Mode = mode;
        TimeLimitSeconds = mode == TrainingMode.Time ? Math.Max(1, timeLimitSeconds) : 0;
    }

    public TrainingMode Mode { get; }
    public int TimeLimitSeconds { get; }
    public SessionState State { get; private set; } = SessionState.NotStarted;

    public string Target => _target;
    public int Length => _target.Length;
    /// <summary>Позиция курсора = количество введённых символов.</summary>
    public int Position => _input.Length;

    public int TotalKeystrokes { get; private set; }
    public int ErrorKeystrokes { get; private set; }

    public IReadOnlyList<double> WpmTimeline => _timeline;

    public TimeSpan Elapsed
    {
        get
        {
            var e = _stopwatch.Elapsed;
            return TimeLimitSeconds > 0 && e.TotalSeconds > TimeLimitSeconds
                ? TimeSpan.FromSeconds(TimeLimitSeconds)
                : e;
        }
    }

    public double RemainingSeconds =>
        TimeLimitSeconds > 0 ? Math.Max(0, TimeLimitSeconds - Elapsed.TotalSeconds) : 0;

    public bool TypeChar(char c)
    {
        if (State is SessionState.Paused or SessionState.Finished) return false;
        if (Position >= _target.Length) return false;

        if (State == SessionState.NotStarted)
        {
            State = SessionState.Running;
            _stopwatch.Start();
        }

        char expected = _target[Position];
        bool ok = c == expected;
        TotalKeystrokes++;
        if (!ok)
        {
            ErrorKeystrokes++;
            _mistakes[expected] = _mistakes.GetValueOrDefault(expected) + 1;
        }
        _input.Append(c);

        if (Position >= _target.Length) Finish();
        return ok;
    }

    public void Backspace()
    {
        if (State == SessionState.Running && _input.Length > 0) _input.Length--;
    }

    public void BackspaceWord()
    {
        if (State != SessionState.Running) return;
        int i = _input.Length;
        while (i > 0 && _input[i - 1] == ' ') i--;
        while (i > 0 && _input[i - 1] != ' ') i--;
        _input.Length = i;
    }

    public void Pause()
    {
        if (State != SessionState.Running) return;
        _stopwatch.Stop();
        State = SessionState.Paused;
    }

    public void Resume()
    {
        if (State != SessionState.Paused) return;
        _stopwatch.Start();
        State = SessionState.Running;
    }

    public void Update()
    {
        if (State != SessionState.Running) return;
        SampleTimeline();
        if (TimeLimitSeconds > 0 && _stopwatch.Elapsed.TotalSeconds >= TimeLimitSeconds) Finish();
    }


    public void Finish()
    {
        if (State == SessionState.Finished) return;
        _stopwatch.Stop();
        SampleTimeline();
        if (_timeline.Count == 0 || Elapsed.TotalSeconds - _sampledSeconds > 0.3)
            _timeline.Add(Math.Round(Wpm, 1));
        State = SessionState.Finished;
    }

    public void Extend(string more)
    {
        if (State != SessionState.Finished && !string.IsNullOrEmpty(more)) _target += more;
    }

    public CharState GetCharState(int index)
    {
        if (index >= _input.Length) return CharState.Untyped;
        return _input[index] == _target[index] ? CharState.Correct : CharState.Incorrect;
    }

    public char TypedAt(int index) => index < _input.Length ? _input[index] : '\0';

    public int CorrectChars
    {
        get
        {
            int n = 0;
            for (int i = 0; i < _input.Length; i++)
                if (_input[i] == _target[i]) n++;
            return n;
        }
    }

    public int IncorrectChars => Position - CorrectChars;

    /// <summary>WPM: (верные символы / 5) / минуты. «Слово» = 5 символов, включая пробел.</summary>
    public double Wpm => CalcWpm(CorrectChars, Elapsed.TotalSeconds);

    public double RawWpm => CalcWpm(Position, Elapsed.TotalSeconds);
    public double Accuracy => TotalKeystrokes == 0 ? 100 : 100.0 * (TotalKeystrokes - ErrorKeystrokes) / TotalKeystrokes;

    public int TotalWords => _target.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    public int CompletedWords
    {
        get
        {
            int n = 0;
            for (int i = 0; i < _input.Length; i++) if (_input[i] == ' ') n++;
            return State == SessionState.Finished && Mode != TrainingMode.Time ? TotalWords : n;
        }
    }

    public double ProgressPercent => _target.Length == 0 ? 0 : 100.0 * Position / _target.Length;

    public SessionResult BuildResult(string dictionaryName, Difficulty difficulty, int taskSize, string app) => new()
    {
        Date = DateTime.Now,
        App = app,
        DictionaryName = dictionaryName,
        Mode = Mode,
        Difficulty = difficulty,
        TaskSize = taskSize,
        DurationSeconds = Math.Round(Elapsed.TotalSeconds, 2),
        Wpm = Math.Round(Wpm, 1),
        RawWpm = Math.Round(RawWpm, 1),
        Accuracy = Math.Round(Accuracy, 1),
        CorrectChars = CorrectChars,
        IncorrectChars = IncorrectChars,
        TotalKeystrokes = TotalKeystrokes,
        ErrorKeystrokes = ErrorKeystrokes,
        WpmTimeline = new List<double>(_timeline),
        ProblemChars = _mistakes
            .OrderByDescending(kv => kv.Value)
            .ToDictionary(kv => kv.Key.ToString(), kv => kv.Value)
    };

    private void SampleTimeline()
    {
        int seconds = (int)Elapsed.TotalSeconds;
        while (_sampledSeconds < seconds)
        {
            _sampledSeconds++;
            _timeline.Add(Math.Round(CalcWpm(CorrectChars, _sampledSeconds), 1));
        }
    }

    private static double CalcWpm(int chars, double seconds) =>
        seconds < 0.5 ? 0 : chars / 5.0 / (seconds / 60.0);
}
