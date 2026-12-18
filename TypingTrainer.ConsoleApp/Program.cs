using System.Text;
using TypingTrainer.ConsoleApp;
using TypingTrainer.Core;

try
{
    Console.OutputEncoding = Encoding.UTF8;
    // UTF-16 на вводе — чтобы Console.ReadLine корректно читал кириллицу в Windows.
    if (OperatingSystem.IsWindows()) Console.InputEncoding = Encoding.Unicode;
    Console.Title = "Тренажёр набора текста — консоль";
}
catch
{
    // Консоль может не поддерживать смену кодировки/заголовка — не критично.
}

if (Console.IsInputRedirected)
{
    Console.WriteLine("Программа интерактивная: запустите её в обычном окне терминала.");
    return 1;
}

TrainerData data;
try
{
    data = TrainerData.Open();
}
catch (Exception ex)
{
    Ui.Error("Не удалось открыть папку с данными: " + ex.Message);
    return 1;
}

try
{
    new MainMenu(data).Run();
}
catch (InputClosedException)
{
    // Поток ввода закрыт (Ctrl+Z / Ctrl+C) — просто выходим.
}
finally
{
    Console.ResetColor();
    Console.CursorVisible = true;
}

Console.WriteLine();
Console.WriteLine("До встречи!");
return 0;
