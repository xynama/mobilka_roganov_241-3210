using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace TypingTrainer.Gui.Controls;

public sealed record ChartSeries(string Name, IReadOnlyList<double> Values, Brush Stroke, double Thickness = 2.5, bool Dashed = false);

/// <summary>Простой линейный график без сторонних библиотек.</summary>
public sealed class LineChart : FrameworkElement
{
    private IReadOnlyList<ChartSeries> _series = Array.Empty<ChartSeries>();

    /// <summary>Подпись под точкой i на оси X.</summary>
    public Func<int, string>? XLabel { get; set; }

    public string EmptyText { get; set; } = "Нет данных";

    public void SetSeries(params ChartSeries[] series)
    {
        _series = series;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 80 || h < 50) return;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        var data = _series.Where(s => s.Values.Count > 0).ToList();
        if (data.Count == 0)
        {
            var empty = Text(EmptyText, 14, Theme.Sub, dpi);
            dc.DrawText(empty, new Point((w - empty.Width) / 2, (h - empty.Height) / 2));
            return;
        }

        const double left = 42, right = 14, top = 26, bottom = 26;
        var plot = new Rect(left, top, Math.Max(1, w - left - right), Math.Max(1, h - top - bottom));
        double max = NiceCeiling(data.SelectMany(s => s.Values).Max());
        int n = data.Max(s => s.Values.Count);

        // Сетка и подписи оси Y
        var gridPen = new Pen(Theme.GridLine, 1);
        gridPen.Freeze();
        for (int i = 0; i <= 4; i++)
        {
            double v = max * i / 4;
            double y = plot.Bottom - plot.Height * i / 4;
            dc.DrawLine(gridPen, new Point(plot.Left, y), new Point(plot.Right, y));
            var label = Text(v.ToString("0", CultureInfo.InvariantCulture), 11, Theme.Sub, dpi);
            dc.DrawText(label, new Point(left - 8 - label.Width, y - label.Height / 2));
        }

        double X(int i) => n == 1 ? plot.Left + plot.Width / 2 : plot.Left + plot.Width * i / (n - 1);
        double Y(double v) => plot.Bottom - plot.Height * (v / max);

        // Подписи оси X (не больше ~10)
        int step = Math.Max(1, (int)Math.Ceiling(n / 10.0));
        for (int i = 0; i < n; i += step)
        {
            var label = Text(XLabel?.Invoke(i) ?? (i + 1).ToString(), 11, Theme.Sub, dpi);
            dc.DrawText(label, new Point(X(i) - label.Width / 2, plot.Bottom + 6));
        }

        // Линии
        foreach (var s in data)
        {
            var pen = new Pen(s.Stroke, s.Thickness)
            {
                LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            if (s.Dashed) pen.DashStyle = DashStyles.Dash;
            pen.Freeze();

            if (s.Values.Count == 1)
            {
                dc.DrawEllipse(s.Stroke, null, new Point(X(0), Y(s.Values[0])), 4, 4);
                continue;
            }

            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(X(0), Y(s.Values[0])), false, false);
                for (int i = 1; i < s.Values.Count; i++)
                    ctx.LineTo(new Point(X(i), Y(s.Values[i])), true, true);
            }
            geo.Freeze();
            dc.DrawGeometry(null, pen, geo);

            if (!s.Dashed && s.Values.Count <= 40)
            {
                var dotPen = new Pen(s.Stroke, 2);
                dotPen.Freeze();
                for (int i = 0; i < s.Values.Count; i++)
                    dc.DrawEllipse(Theme.Bg, dotPen, new Point(X(i), Y(s.Values[i])), 3, 3);
            }
        }

        // Легенда
        double lx = plot.Right;
        foreach (var s in Enumerable.Reverse(data))
        {
            var label = Text(s.Name, 12, Theme.Sub, dpi);
            lx -= label.Width;
            dc.DrawText(label, new Point(lx, 2));
            lx -= 18;
            dc.DrawRectangle(s.Stroke, null, new Rect(lx, 9, 12, 3));
            lx -= 16;
        }
    }

    private static double NiceCeiling(double v)
    {
        if (v <= 10) return 10;
        double step = v <= 100 ? 20 : v <= 200 ? 40 : 100;
        return Math.Ceiling(v / step) * step;
    }

    private static FormattedText Text(string s, double size, Brush brush, double dpi) =>
        new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), size, brush, dpi);
}
