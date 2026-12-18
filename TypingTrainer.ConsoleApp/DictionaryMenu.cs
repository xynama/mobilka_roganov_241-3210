using TypingTrainer.Core;
using TypingTrainer.Core.Models;

namespace TypingTrainer.ConsoleApp;

/// <summary>Создание, просмотр, редактирование, удаление, импорт и экспорт словарей.</summary>
internal sealed class DictionaryMenu
{
    private readonly TrainerData _data;

    public DictionaryMenu(TrainerData data) => _data = data;

    public void Run()
    {
        while (true)
        {
            Ui.Header("Словари");
            var list = _data.Dictionaries.GetAll();
            DictionaryPicker.PrintList(_data, list);
            Ui.Hint("Папка словарей: " + _data.Dictionaries.DirectoryPath);
            Console.WriteLine();

            int c = Ui.Menu(new[]
            {
                "Просмотреть словарь",
                "Создать словарь",
                "Редактировать словарь",
                "Удалить словарь",
                "Импорт из файла (.json / .txt)",
                "Экспорт в файл (.json)",
                "Восстановить стандартные словари"
            });

            try
            {
                switch (c)
                {
                    case 0: return;
                    case 1: View(); break;
                    case 2: Create(); break;
                    case 3: Edit(); break;
                    case 4: Delete(); break;
                    case 5: Import(); break;
                    case 6: Export(); break;
                    case 7:
                        int n = _data.Dictionaries.RestoreDefaults();
                        if (n > 0) Ui.Success($"Восстановлено словарей: {n}.");
                        else Ui.Hint("Все стандартные словари уже на месте.");
                        Ui.WaitKey();
                        break;
                }
            }
            catch (TrainerException ex)
            {
                Ui.Error(ex.Message);
                Ui.WaitKey();
            }
        }
    }

    private WordDictionary? Choose(string title)
    {
        Ui.Header(title);
        return DictionaryPicker.Pick(_data);
    }

    private void View()
    {
        var d = Choose("Просмотр словаря");
        if (d == null) return;
        Show(d);
        Ui.WaitKey();
    }

    private static void Show(WordDictionary d)
    {
        Ui.Header("Словарь «" + d.Name + "»");
        Ui.Field("Название:", d.Name);
        Ui.Field("Описание:", string.IsNullOrEmpty(d.Description) ? "—" : d.Description);
        Ui.Field("Язык:", string.IsNullOrEmpty(d.Language) ? "—" : d.Language);
        Ui.Field("Файл:", d.FilePath ?? "—", ConsoleColor.DarkGray);
        Console.WriteLine();
        if (d.IsEmpty) Ui.Warn("Словарь пуст: тренировка по нему невозможна.");

        Ui.Line($"  Слова ({d.Words.Count}):", Ui.Accent);
        if (d.Words.Count == 0) Ui.Hint("нет");
        else
        {
            var shown = d.Words.Take(150).ToList();
            Ui.Line("  " + WrapWords(shown, Ui.Width - 4));
            if (d.Words.Count > shown.Count) Ui.Hint($"… и ещё {d.Words.Count - shown.Count}");
        }
        Console.WriteLine();
        Ui.Line($"  Тексты ({d.Texts.Count}):", Ui.Accent);
        if (d.Texts.Count == 0) Ui.Hint("нет");
        for (int i = 0; i < d.Texts.Count; i++)
            Ui.Line($"  {i + 1}. {Ui.Truncate(d.Texts[i], Ui.Width - 10)}");
    }

    private static string WrapWords(List<string> words, int width)
    {
        var lines = new List<string>();
        var cur = "";
        foreach (var w in words)
        {
            if (cur.Length + w.Length + 1 > width && cur.Length > 0) { lines.Add(cur); cur = ""; }
            cur += (cur.Length > 0 ? " " : "") + w;
        }
        if (cur.Length > 0) lines.Add(cur);
        return string.Join(Environment.NewLine + "  ", lines);
    }

    private string ReadNewName(string prompt, string? current = null)
    {
        while (true)
        {
            var name = Ui.ReadRequired(prompt);
            var existing = _data.Dictionaries.Find(name);
            if (existing != null && existing.FilePath != null && existing.Name != current)
            {
                Ui.Error($"Словарь «{existing.Name}» уже существует. Введите другое название.");
                continue;
            }
            return name;
        }
    }

    private void Create()
    {
        Ui.Header("Новый словарь");
        var d = new WordDictionary
        {
            Name = ReadNewName("Название: "),
            Description = Ui.ReadLine("Описание (можно оставить пустым): "),
            Language = Ui.ReadLine("Язык, например ru или en (можно пусто): ")
        };
        Console.WriteLine();
        d.Words = Ui.ReadLines("Введите слова через пробел (можно в несколько строк). Пустая строка — конец ввода:");
        Console.WriteLine();
        d.Texts = Ui.ReadLines("Введите тексты: каждая строка — отдельный текст. Пустая строка — конец ввода:");
        Console.WriteLine();

        if (d.Words.Count == 0 && d.Texts.Count == 0 &&
            !Ui.Confirm("Словарь пустой — тренироваться по нему будет нельзя. Всё равно сохранить?"))
            return;

        Save(d);
    }

    private bool Save(WordDictionary d)
    {
        try
        {
            _data.Dictionaries.Save(d);
            Ui.Success($"Словарь «{d.Name}» сохранён ({d.Summary}).");
            Ui.WaitKey();
            return true;
        }
        catch (DictionaryValidationException ex)
        {
            foreach (var e in ex.Errors) Ui.Error(e);
            Ui.WaitKey();
            return false;
        }
    }

    private void Edit()
    {
        var d = Choose("Редактирование словаря");
        if (d == null) return;

        while (true)
        {
            Ui.Header($"Редактирование «{d.Name}»");
            Ui.Field("Описание:", string.IsNullOrEmpty(d.Description) ? "—" : d.Description);
            Ui.Field("Содержимое:", d.Summary);
            Console.WriteLine();

            int c = Ui.Menu(new[]
            {
                "Переименовать",
                "Изменить описание",
                "Добавить слова",
                "Удалить слова",
                "Заменить все слова",
                "Добавить текст",
                "Удалить текст",
                "Показать содержимое"
            }, "Готово");
            if (c == 0) return;

            var backup = d.Clone();
            switch (c)
            {
                case 1: d.Name = ReadNewName("Новое название: ", d.Name); break;
                case 2: d.Description = Ui.ReadLine("Новое описание: "); break;
                case 3:
                    d.Words.AddRange(Ui.ReadLines("Новые слова через пробел. Пустая строка — конец ввода:"));
                    break;
                case 4: RemoveWords(d); break;
                case 5:
                    var words = Ui.ReadLines("Все слова заново (старые будут удалены). Пустая строка — конец ввода:");
                    if (words.Count == 0 && !Ui.Confirm("Список пуст — удалить все слова?")) continue;
                    d.Words = words;
                    break;
                case 6:
                    var text = Ui.ReadLine("Текст одной строкой: ");
                    if (text.Length == 0) { Ui.Error("Пустой текст не добавлен."); Ui.WaitKey(); continue; }
                    d.Texts.Add(text);
                    break;
                case 7: RemoveText(d); break;
                case 8: Show(d); Ui.WaitKey(); continue;
            }

            if (!Save(d))
            {
                // Откатываем изменения, если сохранить не удалось.
                d.Name = backup.Name; d.Description = backup.Description;
                d.Words = backup.Words; d.Texts = backup.Texts;
            }
        }
    }

    private static void RemoveWords(WordDictionary d)
    {
        if (d.Words.Count == 0) { Ui.Warn("В словаре нет слов."); return; }
        var input = Ui.ReadLine("Слова для удаления через пробел: ")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int removed = 0;
        var notFound = new List<string>();
        foreach (var w in input)
        {
            if (d.Words.Remove(w)) removed++;
            else notFound.Add(w);
        }
        Ui.Hint($"Удалено слов: {removed}.");
        if (notFound.Count > 0) Ui.Warn("Не найдены: " + string.Join(", ", notFound));
    }

    private static void RemoveText(WordDictionary d)
    {
        if (d.Texts.Count == 0) { Ui.Warn("В словаре нет текстов."); return; }
        for (int i = 0; i < d.Texts.Count; i++)
            Ui.Line($"  {i + 1}. {Ui.Truncate(d.Texts[i], Ui.Width - 10)}");
        int n = Ui.ReadInt("Номер текста для удаления (0 — отмена)", 0, d.Texts.Count);
        if (n > 0) d.Texts.RemoveAt(n - 1);
    }

    private void Delete()
    {
        var d = Choose("Удаление словаря");
        if (d == null) return;
        if (!Ui.Confirm($"Удалить словарь «{d.Name}» без возможности восстановления?")) return;
        _data.Dictionaries.Delete(d);
        if (_data.Settings.LastDictionary == d.Name)
        {
            _data.Settings.LastDictionary = null;
            _data.SaveSettings();
        }
        Ui.Success("Словарь удалён.");
        Ui.WaitKey();
    }

    private void Import()
    {
        Ui.Header("Импорт словаря");
        Ui.Hint("Поддерживаются: .json (формат программы или массив слов [\"a\", \"b\"]) и .txt (обычный текст).");
        Ui.Hint("Подсказка: файл можно перетащить мышью в окно консоли — путь вставится сам.");
        Console.WriteLine();
        var path = Ui.ReadLine("Путь к файлу (пусто — отмена): ");
        if (path.Length == 0) return;
        try
        {
            var d = _data.Dictionaries.Import(path);
            Ui.Success($"Импортирован словарь «{d.Name}» ({d.Summary}).");
        }
        catch (TrainerException ex)
        {
            Ui.Error("Импорт не выполнен: " + ex.Message);
        }
        Ui.WaitKey();
    }

    private void Export()
    {
        var d = Choose("Экспорт словаря");
        if (d == null) return;
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var defaultPath = Path.Combine(desktop, Core.Storage.DictionaryRepository.SafeFileName(d.Name) + ".json");
        var path = Ui.ReadLine($"Куда сохранить [Enter = {defaultPath}]: ");
        if (path.Length == 0) path = defaultPath;
        if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) path += ".json";
        if (File.Exists(path.Trim('"')) && !Ui.Confirm("Файл уже существует. Перезаписать?")) return;
        _data.Dictionaries.Export(d, path);
        Ui.Success("Словарь экспортирован: " + Path.GetFullPath(path.Trim('"')));
        Ui.WaitKey();
    }
}
