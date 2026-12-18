using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using TypingTrainer.Core;
using TypingTrainer.Core.Models;
using TypingTrainer.Core.Storage;

namespace TypingTrainer.Gui.Views;

public partial class DictionariesView : UserControl
{
    private readonly TrainerData _data = App.Data;
    private WordDictionary? _editing;   // null + _isNew = создаётся новый
    private bool _isNew;
    private bool _dirty;
    private bool _suppress;

    /// <summary>Пользователь хочет тренироваться по выбранному словарю.</summary>
    public event Action<string>? TrainRequested;

    public DictionariesView() => InitializeComponent();

    public void Refresh(string? selectName = null)
    {
        var list = _data.Dictionaries.GetAll();

        LoadErrors.Visibility = _data.Dictionaries.LoadErrors.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        LoadErrors.Text = "Пропущены повреждённые файлы:\n" + string.Join("\n", _data.Dictionaries.LoadErrors);

        var name = selectName ?? _editing?.Name;
        _suppress = true;
        DictList.ItemsSource = list;
        DictList.SelectedItem = list.FirstOrDefault(d => d.Name == name) ?? list.FirstOrDefault();
        _suppress = false;

        LoadEditor(DictList.SelectedItem as WordDictionary);
    }

    private void LoadEditor(WordDictionary? d)
    {
        _suppress = true;
        _editing = d;
        _isNew = false;
        Editor.IsEnabled = d != null;
        NameBox.Text = d?.Name ?? "";
        LangBox.Text = d?.Language ?? "";
        DescBox.Text = d?.Description ?? "";
        WordsBox.Text = d == null ? "" : string.Join(" ", d.Words);
        TextsBox.Text = d == null ? "" : string.Join(Environment.NewLine + Environment.NewLine, d.Texts);
        _suppress = false;
        _dirty = false;
        UpdateCounters();
        SetStatus(d == null ? "Словарей нет — создайте новый или импортируйте из файла." : "", Theme.Sub);
    }

    private static List<string> ParseWords(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();

    private static List<string> ParseTexts(string text) =>
        Regex.Split(text, @"\r?\n\s*\r?\n").Select(t => t.Trim()).Where(t => t.Length > 0).ToList();

    private void UpdateCounters()
    {
        WordsCount.Text = $"слов: {ParseWords(WordsBox.Text).Distinct().Count()}";
        TextsCount.Text = $"текстов: {ParseTexts(TextsBox.Text).Count}";
        bool exists = _editing != null && !_isNew;
        DeleteButton.IsEnabled = exists;
        ExportButton.IsEnabled = exists;
        TrainButton.IsEnabled = exists;
        RevertButton.IsEnabled = _dirty;
    }

    private void SetStatus(string text, Brush brush)
    {
        StatusText.Text = text;
        StatusText.Foreground = brush;
    }

    private bool ConfirmDiscard()
    {
        if (!_dirty) return true;
        return MessageBox.Show(Window.GetWindow(this)!, "Есть несохранённые изменения. Отменить их?",
            "Словари", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }

    private void Field_Changed(object sender, TextChangedEventArgs e)
    {
        if (_suppress) return;
        _dirty = true;
        UpdateCounters();
        SetStatus("Есть несохранённые изменения", Theme.Accent);
    }

    private void DictList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress) return;
        if (!ConfirmDiscard())
        {
            // Возвращаем выделение на редактируемый словарь.
            _suppress = true;
            DictList.SelectedItem = e.RemovedItems.Count > 0 ? e.RemovedItems[0] : null;
            _suppress = false;
            return;
        }
        LoadEditor(DictList.SelectedItem as WordDictionary);
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscard()) return;
        _suppress = true;
        DictList.SelectedItem = null;
        _suppress = false;

        LoadEditor(new WordDictionary { Name = _data.Dictionaries.UniqueName("Новый словарь") });
        _isNew = true;
        _dirty = true;
        UpdateCounters();
        SetStatus("Новый словарь — заполните поля и нажмите «Сохранить»", Theme.Accent);
        NameBox.Focus();
        NameBox.SelectAll();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_editing == null) return;
        var d = _isNew ? new WordDictionary() : _editing.Clone();
        d.Name = NameBox.Text;
        d.Language = LangBox.Text;
        d.Description = DescBox.Text;
        d.Words = ParseWords(WordsBox.Text);
        d.Texts = ParseTexts(TextsBox.Text);

        if (d.Words.Count == 0 && d.Texts.Count == 0 &&
            MessageBox.Show(Window.GetWindow(this)!, "Словарь пустой — тренироваться по нему будет нельзя. Всё равно сохранить?",
                "Словари", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            _data.Dictionaries.Save(d);
            _dirty = false;
            Refresh(d.Name);
            SetStatus($"Сохранено ✓  ({d.Summary})", Theme.Ok);
        }
        catch (TrainerException ex)
        {
            SetStatus(ex.Message, Theme.Error);
        }
    }

    private void Revert_Click(object sender, RoutedEventArgs e)
    {
        _dirty = false;
        if (_isNew) Refresh();
        else Refresh(_editing?.Name);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_editing == null || _isNew) return;
        if (MessageBox.Show(Window.GetWindow(this)!, $"Удалить словарь «{_editing.Name}»? Это действие нельзя отменить.",
                "Удаление словаря", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        try
        {
            var name = _editing.Name;
            _data.Dictionaries.Delete(_editing);
            if (_data.Settings.LastDictionary == name)
            {
                _data.Settings.LastDictionary = null;
                _data.SaveSettings();
            }
            _editing = null;
            _dirty = false;
            Refresh();
            SetStatus($"Словарь «{name}» удалён", Theme.Sub);
        }
        catch (TrainerException ex)
        {
            SetStatus(ex.Message, Theme.Error);
        }
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscard()) return;
        var dlg = new OpenFileDialog
        {
            Title = "Импорт словаря",
            Filter = "Словари (*.json;*.txt)|*.json;*.txt|Все файлы (*.*)|*.*"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            var d = _data.Dictionaries.Import(dlg.FileName);
            _dirty = false;
            Refresh(d.Name);
            SetStatus($"Импортирован словарь «{d.Name}» ({d.Summary})", Theme.Ok);
        }
        catch (TrainerException ex)
        {
            MessageBox.Show(Window.GetWindow(this)!, "Импорт не выполнен:\n" + ex.Message, "Импорт словаря",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        if (_editing == null || _isNew) return;
        var dlg = new SaveFileDialog
        {
            Title = "Экспорт словаря",
            Filter = "Словарь JSON (*.json)|*.json",
            FileName = DictionaryRepository.SafeFileName(_editing.Name) + ".json"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            _data.Dictionaries.Export(_editing, dlg.FileName);
            SetStatus("Экспортировано: " + dlg.FileName, Theme.Ok);
        }
        catch (TrainerException ex)
        {
            SetStatus(ex.Message, Theme.Error);
        }
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscard()) return;
        try
        {
            int n = _data.Dictionaries.RestoreDefaults();
            _dirty = false;
            Refresh();
            SetStatus(n > 0 ? $"Восстановлено стандартных словарей: {n}" : "Все стандартные словари уже на месте",
                n > 0 ? Theme.Ok : Theme.Sub);
        }
        catch (TrainerException ex)
        {
            SetStatus(ex.Message, Theme.Error);
        }
    }

    private void Train_Click(object sender, RoutedEventArgs e)
    {
        if (_editing == null || _isNew) return;
        if (_dirty)
        {
            var answer = MessageBox.Show(Window.GetWindow(this)!, "Сохранить изменения перед тренировкой?", "Словари",
                MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Cancel) return;
            if (answer == MessageBoxResult.Yes)
            {
                Save_Click(sender, e);
                if (_dirty) return;   // сохранение не удалось
            }
            else _dirty = false;
        }
        TrainRequested?.Invoke(_editing.Name);
    }
}
