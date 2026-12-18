using TypingTrainer.Core;

namespace TypingTrainer.ConsoleApp;

internal sealed class MainMenu
{
    private readonly TrainerData _data;

    public MainMenu(TrainerData data) => _data = data;

    public void Run()
    {
        if (_data.StartupMessages.Count > 0)
        {
            Ui.Header("Добро пожаловать");
            foreach (var m in _data.StartupMessages) Ui.Warn(m);
            Ui.WaitKey();
        }

        while (true)
        {
            Ui.Header("Главное меню");
            var dictCount = _data.Dictionaries.GetAll().Count;
            var stats = _data.Stats.Load();
            Ui.Field("Словарей:", dictCount.ToString());
            Ui.Field("Тренировок:", stats.Count.ToString());
            if (stats.Count > 0) Ui.Field("Лучший результат:", $"{stats.Max(s => s.Wpm):0.#} WPM");
            Ui.Field("Настройки:", _data.Settings.Describe());
            Console.WriteLine();

            int choice = Ui.Menu(new[]
            {
                "Начать тренировку",
                "Словари",
                "Статистика и рекорды",
                "Настройки"
            }, "Выход");

            if (choice == 0) return;
            try
            {
                switch (choice)
                {
                    case 1: new TrainingScreen(_data).Start(); break;
                    case 2: new DictionaryMenu(_data).Run(); break;
                    case 3: new StatsMenu(_data).Run(); break;
                    case 4: new SettingsMenu(_data).Run(); break;
                }
            }
            catch (InputClosedException) { throw; }
            catch (Exception ex)
            {
                // Любая непредвиденная ошибка не должна ронять программу.
                Console.ResetColor();
                Console.CursorVisible = true;
                Console.WriteLine();
                Ui.Error("Произошла ошибка: " + ex.Message);
                Ui.WaitKey();
            }
        }
    }
}
