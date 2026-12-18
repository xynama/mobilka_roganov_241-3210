namespace TypingTrainer.Core.Services;

public readonly record struct TextLine(int Start, int Length)
{
    public int End => Start + Length;
}

/// <summary>Перенос текста по словам на строки фиксированной ширины (моноширинный шрифт).</summary>
public static class TextLayout
{
    public static List<TextLine> Wrap(string text, int width)
    {
        width = Math.Max(5, width);
        var lines = new List<TextLine>();
        int start = 0;
        while (start < text.Length)
        {
            int remaining = text.Length - start;
            if (remaining <= width)
            {
                lines.Add(new TextLine(start, remaining));
                break;
            }
            // Ищем последний пробел, помещающийся в строку; пробел остаётся в конце строки.
            int space = text.LastIndexOf(' ', start + width - 1, width);
            int length = space >= start ? space - start + 1 : width;
            lines.Add(new TextLine(start, length));
            start += length;
        }
        if (lines.Count == 0) lines.Add(new TextLine(0, 0));
        return lines;
    }

    public static int LineOf(IReadOnlyList<TextLine> lines, int position)
    {
        for (int i = 0; i < lines.Count; i++)
            if (position < lines[i].End) return i;
        return lines.Count - 1;
    }

    public static int FirstVisibleLine(int caretLine, int lineCount, int visible)
    {
        int first = Math.Max(0, caretLine - 1);
        if (lineCount - first < visible) first = Math.Max(0, lineCount - visible);
        return first;
    }
}
