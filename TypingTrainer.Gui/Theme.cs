using System.Windows;
using System.Windows.Media;

namespace TypingTrainer.Gui;

/// <summary>Доступ к цветам темы из кода.</summary>
internal static class Theme
{
    public static Brush Get(string key) => (Brush)Application.Current.Resources[key];

    public static Brush Bg => Get("BgBrush");
    public static Brush Sub => Get("SubBrush");
    public static Brush Text => Get("TextBrush");
    public static Brush Accent => Get("AccentBrush");
    public static Brush AccentSoft => Get("AccentSoftBrush");
    public static Brush Error => Get("ErrorBrush");
    public static Brush ErrorSoft => Get("ErrorSoftBrush");
    public static Brush Ok => Get("OkBrush");
    public static Brush Info => Get("InfoBrush");
    public static Brush GridLine => Get("GridLineBrush");
    public static Brush Panel2 => Get("Panel2Brush");
    public static FontFamily Mono => (FontFamily)Application.Current.Resources["MonoFont"];
}
