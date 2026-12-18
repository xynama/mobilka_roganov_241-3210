using System.Windows;
using TypingTrainer.Core;

namespace TypingTrainer.Gui;

public partial class App : Application
{
    /// <summary>Общие данные (словари, статистика, настройки) — те же файлы, что и у консольной версии.</summary>
    public static TrainerData Data { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show("Непредвиденная ошибка:\n" + args.Exception.Message,
                "Тренажёр набора", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            Data = TrainerData.Open();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось открыть папку с данными:\n" + ex.Message,
                "Тренажёр набора", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        if (Data.StartupMessages.Count > 0)
            MessageBox.Show(window, string.Join("\n\n", Data.StartupMessages),
                "Тренажёр набора", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
