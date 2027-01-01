using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

internal sealed class RepairExample
{
    internal const int Limit = 180;
    internal const int MaxParagraph = 8192;
    internal readonly string Before, After, Reading, Title;

    internal RepairExample(string before, string after, string reading = null)
    {
        Before = before;
        After = after;
        Reading = reading;
        Title = reading != null ? "Furigana" :
            before.Count(c => c == '\n') > after.Count(c => c == '\n') ? "Line breaks" : "Spacing";
    }

    internal static string Excerpt(string text, int difference)
    {
        if (text.Length == 0) return text;
        int start = Math.Max(0, difference - 60);
        if (start > 0 && Char.IsLowSurrogate(text[start])) start--;
        int end = Math.Min(text.Length, start + Limit - 2);
        if (Char.IsHighSurrogate(text[end - 1])) end--;
        return (start > 0 ? "…" : "") + text.Substring(start, end - start) + (end < text.Length ? "…" : "");
    }

    internal static string PlainParagraph(XElement paragraph)
    {
        var only = paragraph.FirstNode as XText;
        if (only != null && only.NextNode == null) return only.Value;
        var text = new StringBuilder();
        foreach (var node in paragraph.Nodes())
        {
            var part = node as XText;
            if (part != null)
            {
                if (text.Length + part.Value.Length > MaxParagraph) return null;
                text.Append(part.Value);
            }
            else
            {
                var element = node as XElement;
                if (element == null || element.Name.Namespace != paragraph.Name.Namespace) return null;
                if (element.Name.LocalName == "br" && element.FirstNode == null) text.Append('\n');
                else if ((element.Name.LocalName == "em" || element.Name.LocalName == "strong" ||
                          element.Name.LocalName == "i" || element.Name.LocalName == "b") &&
                         !element.HasAttributes && element.Nodes().All(n => n.NodeType == System.Xml.XmlNodeType.Text))
                    text.Append(element.Value);
                else return null;
                if (text.Length > MaxParagraph) return null;
            }
        }
        return text.ToString();
    }
}

public sealed partial class Result
{
    internal readonly List<RepairExample> Examples = new List<RepairExample>();
    internal bool HasRoom { get { return Examples.Count < 3; } }

    internal void Remember(string before, string after, string reading = null)
    {
        if (!HasRoom || before == null || after == null || before == after) return;
        if (before.Length > RepairExample.Limit || after.Length > RepairExample.Limit)
        {
            if (reading != null) return;
            int difference = 0;
            while (difference < before.Length && difference < after.Length && before[difference] == after[difference])
                difference++;
            before = RepairExample.Excerpt(before, difference);
            after = RepairExample.Excerpt(after, difference);
            if (before == after) return;
        }
        var example = new RepairExample(before, after, reading);
        if (!Examples.Any(e => e.Title == example.Title)) Examples.Add(example);
    }
}
