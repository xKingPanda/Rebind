using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

static class TextFix
{
    const string Kanji = @"[㐀-䶿一-鿿々〆〇ヶヵ豈-﫿]";
    const string Reading = @"(?<reading>[ぁ-ゖァ-ヺーゝゞヽヾ゙゚・]{1,80})";
    static readonly Regex Aozora = new Regex(@"(?:[｜|](?<base>[^\s｜|《》]{1,60})|(?<![｜|])(?<!"
        + Kanji + @")(?<base>" + Kanji + @"+))《" + Reading + @"》");
    const string Japanese = @"㐀-䶿一-鿿々〆〇ぁ-ゖァ-ヺーゝゞヽヾ豈-﫿";
    static readonly char[] GapCharacters = { ' ', '\t', '\r', '\n', '\u00a0' };
    static readonly Regex Gap = new Regex(@"(?<=[" + Japanese + @"「『（])[ \t\r\n\u00a0]+(?=[" + Japanese + @"、。！？）」』])");
    static readonly Regex Inline = new Regex(@"(^|(?<=;))\s*(?:display\s*:\s*(?:inline(?:-block)?|block|contents|none)|(?:-webkit-|-epub-)?ruby-position\s*:\s*(?:under|after|inter-character))\s*(?:!\s*important\s*)?(?:;|$)", RegexOptions.IgnoreCase);

    public static string RepairStyle(string style)
    {
        return Inline.Replace(style, "");
    }
    static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "style", "script", "address", "textarea", "pre", "code", "kbd", "samp", "svg", "math", "nav", "rt", "rp", "rb", "rtc" };

    static readonly Regex AfterRuby = new Regex(@"^[ \t\r\n\u00a0]+(?=[" + Japanese + @"、。！？）」』])");
    static readonly Regex BeforeRuby = new Regex(@"(?<=[" + Japanese + @"「『（])[ \t\r\n\u00a0]+$");

    public static void Apply(XDocument doc, ReadingIndex readings, Result result)
    {
        XElement body = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "body");
        if (body != null) Visit(body, readings, result, Language(doc.Root, ""), false);
    }

    static string Language(XElement element, string inherited)
    {
        string value = (string)element.Attribute(XNamespace.Xml + "lang") ?? (string)element.Attribute("lang");
        return value == null ? inherited : value.Split('-')[0].ToLowerInvariant();
    }

    static readonly Regex EnglishSpace = new Regex(@"(?<=[A-Za-z0-9])(?<extra> +)(?=[,;:!?]|\.(?![.0-9]))|(?<=[A-Za-z0-9,.!?'”’]) {2,}(?=[A-Za-z0-9“‘])");
    static readonly Regex LatinWord = new Regex("[A-Za-z]{2,}");
    static readonly Regex EnglishContinuation = new Regex(@"^[ \t\r\n]*[a-z]");
    static readonly Regex EnglishEnd = new Regex(@"(?:[A-Za-z](?:[A-Za-z\u00ad-]| *,)|\b[aI])\z");

    static void Visit(XElement element, ReadingIndex readings, Result result, string language, bool prose, int depth = 0)
    {
        if (depth > 256) throw new System.IO.InvalidDataException("This chapter has too many nested elements.");
        string name = element.Name.LocalName;
        if (Protected.Contains(name) || (string)element.Attribute(XNamespace.Xml + "space") == "preserve"
            || Regex.IsMatch((string)element.Attribute("class") ?? "", @"\b(poem|poetry|verse|stanza|lyrics|haiku|tanka|list)\b", RegexOptions.IgnoreCase)
            || Regex.IsMatch((string)element.Attribute(XName.Get("type", "http://www.idpf.org/2007/ops")) ?? "", @"\b(poem|verse|stanza|lyrics)\b")
            || Regex.IsMatch((string)element.Attribute("style") ?? "", @"white-space\s*:\s*(pre|break-spaces)", RegexOptions.IgnoreCase))
            return;
        if (name == "ruby" || (name == "span" && Role(element) == "ruby"))
        {
            RepairRuby(element, result);
            return;
        }

        language = Language(element, language);
        if (name == "p") prose = true;
        bool english = prose && (language == "en" || language == "");
        string original = name == "p" && result.HasRoom ? RepairExample.PlainParagraph(element) : null;
        int spacing = result.Spacing;
        readings.Restore(element, result);
        if (name == "p") RepairLines(element, english, result);
        XText fragment = null;
        string fragmentBefore = null;
        int breaks = 0, blanks = 0;
        foreach (XNode node in element.Nodes().ToArray())
        {
            if (node.Parent == null) continue;
            XText text = node as XText;
            if (text != null && String.IsNullOrWhiteSpace(text.Value)) continue;
            XElement child = node as XElement;
            if (child != null && !child.HasAttributes && !child.Elements().Any() && String.IsNullOrWhiteSpace(child.Value)
                && !child.Nodes().Any(n => n.NodeType != System.Xml.XmlNodeType.Text))
            {
                if (child.Name.LocalName == "br")
                {
                    blanks = 0;
                    if (++breaks > 2) { child.Remove(); result.Spacing++; }
                    continue;
                }
                if (child.Name.LocalName == "p")
                {
                    breaks = 0;
                    if (++blanks > 1) { child.Remove(); result.Spacing++; }
                    continue;
                }
            }
            breaks = blanks = 0;
            if (child != null) Visit(child, readings, result, language, prose, depth + 1);
            else if (text != null && !(text is XCData))
            {
                string before = text.Value;
                if (english) FixEnglishSpacing(text, result);
                FixText(text, result);
                if (prose && original == null && fragment == null && text.Parent != null && before != text.Value && result.HasRoom)
                {
                    fragment = text;
                    fragmentBefore = before;
                }
            }
        }
        foreach (XElement ruby in element.Elements(element.Name.Namespace + "ruby"))
        {
            if (!ruby.Elements().Any(e => e.Name.LocalName == "rt")) continue;
            TrimGap(ruby.PreviousNode as XText, BeforeRuby, result);
            TrimGap(ruby.NextNode as XText, AfterRuby, result);
        }
        if (original != null && result.Spacing != spacing)
            result.Remember(original, RepairExample.PlainParagraph(element));
        else if (fragment != null)
            result.Remember(fragmentBefore, fragment.Value);
    }

    internal static void FixEnglishSpacing(XText text, Result result)
    {
        if (!LatinWord.IsMatch(text.Value)) return;
        text.Value = EnglishSpace.Replace(text.Value, m => {
            result.Spacing++;
            return m.Groups["extra"].Success ? "" : " ";
        });
    }

    static void RepairLines(XElement paragraph, bool english, Result result)
    {
        XName name = paragraph.Name.Namespace + "br";
        var breaks = paragraph.Elements(name).ToArray();
        for (int i = 0; i < breaks.Length; i++)
        {
            var first = breaks[i];
            var left = first.PreviousNode as XText;
            if (left == null || left is XCData) continue;
            var lines = new List<XText> { left };
            var br = first;
            while (br != null && br.Name == name && !br.HasAttributes && br.FirstNode == null)
            {
                var right = br.NextNode as XText;
                if (right == null || right is XCData) break;
                lines.Add(right);
                br = right.NextNode as XElement;
            }
            if (lines.Count == 1) continue;
            i += lines.Count - 2;
            JoinLines(lines, english, result);
            foreach (var line in lines.Skip(1).Where(t => t.Value.Length == 0))
            {
                line.PreviousNode.Remove();
                line.Remove();
            }
        }
    }

    static readonly char[] Layout = { ' ', '\r', '\n', '\t' };
    static readonly Regex JapaneseEnd = new Regex("[" + Japanese + @"]\z");
    static readonly Regex JapaneseContinuation = new Regex(@"^[ぁ-ゖ、。]");

    internal static void JoinLines(List<XText> lines, bool english, Result result)
    {
        for (int start = 0; start + 1 < lines.Count; start++)
        {
            var joined = new StringBuilder();
            bool prose = lines[start].Value.Contains(" ");
            int end = start;
            while (end + 1 < lines.Count)
            {
                string left = lines[end].Value.TrimEnd(Layout);
                if (end > start) left = left.TrimStart(Layout);
                string right = lines[end + 1].Value.TrimStart(Layout);
                bool japanese = JapaneseEnd.IsMatch(left) && JapaneseContinuation.IsMatch(right);
                if (!japanese && (!english || !EnglishEnd.IsMatch(left) || !EnglishContinuation.IsMatch(right))) break;
                joined.Append(left);
                bool hyphen = left.EndsWith("-", StringComparison.Ordinal) || left.EndsWith("\u00ad", StringComparison.Ordinal);
                if (!japanese && !hyphen) joined.Append(' ');
                end++;
                prose |= japanese || hyphen || lines[end].Value.Contains(" ");
            }
            if (end > start && prose)
            {
                lines[start].Value = joined.Append(lines[end].Value.TrimStart(Layout)).ToString();
                for (int i = start + 1; i <= end; i++) lines[i].Value = "";
                result.Spacing += end - start;
            }
            start = end;
        }
    }

    static void TrimGap(XText text, Regex gap, Result result)
    {
        if (text == null || text is XCData || !gap.IsMatch(text.Value)) return;
        text.Value = gap.Replace(text.Value, "");
        result.Spacing++;
    }

    static string Role(XElement e)
    {
        if (e.Name.LocalName != "span") return e.Name.LocalName;
        foreach (string token in ((string)e.Attribute("class") ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
        {
            switch (token.ToLowerInvariant())
            {
                case "ruby": case "furigana": return "ruby";
                case "rb": case "ruby-base": return "rb";
                case "rt": case "ruby-text": case "ruby-reading": return "rt";
                case "rp": case "ruby-parenthesis": return "rp";
            }
        }
        return "span";
    }

    static void RepairRuby(XElement ruby, Result result)
    {
        if (!ruby.Elements().Any(e => Role(e) == "rt" && !String.IsNullOrWhiteSpace(e.Value))) return;
        bool changed = ruby.Name.LocalName != "ruby";
        ruby.Name = ruby.Name.Namespace + "ruby";
        foreach (XElement e in new[] { ruby }.Concat(ruby.Elements()))
        {
            string role = Role(e);
            if (e != ruby && role != "rb" && role != "rt" && role != "rp") continue;
            if (e.Name.LocalName != role)
            {
                e.Name = e.Name.Namespace + role;
                changed = true;
            }
            XAttribute style = e.Attribute("style");
            if (style == null || !Inline.IsMatch(style.Value)) continue;
            if (role == "rp" && Regex.IsMatch(style.Value, @"display\s*:\s*none", RegexOptions.IgnoreCase)) continue;
            string keep = RepairStyle(style.Value).Trim(' ', ';');
            if (keep.Length == 0) style.Remove();
            else style.Value = keep;
            changed = true;
        }
        if (changed) result.Readings++;
    }

    static void FixText(XText text, Result result)
    {
        string value = text.Value;
        XNamespace ns = text.Parent.Name.Namespace;
        int cursor = 0;
        List<XNode> nodes = null;
        Match first = value.IndexOf('《') < 0 ? Match.Empty : Aozora.Match(value);
        for (Match m = first; m.Success; m = m.NextMatch())
        {
            string word = m.Groups["base"].Value, kana = m.Groups["reading"].Value;
            if (nodes == null) nodes = new List<XNode>();
            if (m.Index > cursor) nodes.Add(new XText(CloseGaps(value.Substring(cursor, m.Index - cursor), result)));
            nodes.Add(new XElement(ns + "ruby", word, new XElement(ns + "rt", kana)));
            if (result.HasRoom) result.Remember(m.Value, word, kana);
            result.Readings++;
            cursor = m.Index + m.Length;
        }
        if (nodes == null)
        {
            string fixedText = CloseGaps(value, result);
            if (fixedText != value) text.Value = fixedText;
            return;
        }
        if (cursor < value.Length) nodes.Add(new XText(CloseGaps(value.Substring(cursor), result)));
        text.ReplaceWith(nodes);
    }

    internal static string CloseGaps(string value, Result result)
    {
        if (value.IndexOfAny(GapCharacters) < 0) return value;
        bool fragmented = value.Trim().Length > 5 && Regex.IsMatch(value, "[" + Japanese + "] [ぁ-ん] ["
            + Japanese + "]");
        return Gap.Replace(value, m => {
            if (!fragmented && m.Value == " " && "、。！？）」』".IndexOf(value[m.Index + 1]) < 0) return m.Value;
            result.Spacing++;
            return "";
        });
    }
}
