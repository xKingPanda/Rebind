using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

static class TextFix
{
    const string Kanji = @"[㐀-䶿一-鿿々〆〇ヶヵ豈-﫿]";
    const string Reading = @"(?<reading>[ぁ-ゖァ-ヺーゝゞヽヾ゙゚・]{1,80})";
    const string Aozora = @"(?:[｜|](?<base>[^\s｜|《》]{1,60})|(?<![｜|])(?<!"
        + Kanji + @")(?<base>" + Kanji + @"+))《" + Reading + @"》";
    const string Parentheses = @"|(?<!" + Kanji + @")(?<base>" + Kanji + @"+)(?:（" + Reading + @"）|\(" + Reading + @"\))";
    const string Japanese = @"㐀-䶿一-鿿々〆〇ぁ-ゖァ-ヺーゝゞヽヾ豈-﫿";
    static readonly Regex Inclusive = new Regex(Aozora + Parentheses);
    static readonly Regex Gap = new Regex(@"(?<=[" + Japanese + @"「『（])[ \t\r\n\u00a0]+(?=[" + Japanese + @"、。！？）」』])");
    static readonly Regex Inline = new Regex(@"(^|(?<=;))\s*(?:display\s*:\s*(?:inline(?:-block)?|block|contents|none)|(?:-webkit-|-epub-)?ruby-position\s*:\s*(?:under|after|inter-character))\s*(?:!\s*important\s*)?(?:;|$)", RegexOptions.IgnoreCase);

    public static string RepairStyle(string style)
    {
        return Inline.Replace(style, "");
    }
    static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "style", "script", "textarea", "pre", "code", "kbd", "samp", "svg", "math", "nav", "rt", "rp", "rb", "rtc" };

    static readonly Regex AfterRuby = new Regex(@"^[ \t\r\n\u00a0]+(?=[" + Japanese + @"、。！？）」』])");
    static readonly Regex BeforeRuby = new Regex(@"(?<=[" + Japanese + @"「『（])[ \t\r\n\u00a0]+$");

    public static void Apply(XDocument doc, ReadingIndex readings, Result result)
    {
        XElement body = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "body");
        if (body != null) Visit(body, readings, result);
    }

    static void Visit(XElement element, ReadingIndex readings, Result result, int depth = 0)
    {
        if (depth > 256) throw new System.IO.InvalidDataException("This chapter has too many nested elements.");
        string name = element.Name.LocalName;
        if (Protected.Contains(name) || (string)element.Attribute(XNamespace.Xml + "space") == "preserve"
            || Regex.IsMatch((string)element.Attribute("class") ?? "", @"\b(poem|poetry|verse|stanza|lyrics|haiku|tanka)\b", RegexOptions.IgnoreCase)
            || Regex.IsMatch((string)element.Attribute(XName.Get("type", "http://www.idpf.org/2007/ops")) ?? "", @"\b(poem|verse|stanza|lyrics)\b")
            || Regex.IsMatch((string)element.Attribute("style") ?? "", @"white-space\s*:\s*(pre|break-spaces)", RegexOptions.IgnoreCase))
            return;
        if (name == "ruby" || (name == "span" && Role(element) == "ruby"))
        {
            RepairRuby(element, result);
            return;
        }

        readings.Restore(element, result);
        if (name == "p")
        {
            foreach (var br in element.Elements(element.Name.Namespace + "br").Where(b => !b.HasAttributes).ToArray())
            {
                if (!IsBrokenLine(br)) continue;
                var next = (XText)br.NextNode;
                ((XText)br.PreviousNode).Value += next.Value;
                next.Remove();
                br.Remove();
                result.Spacing++;
            }
        }
        int breaks = 0, blanks = 0;
        foreach (XNode node in element.Nodes().ToArray())
        {
            if (node.Parent == null) continue;
            XText text = node as XText;
            if (text != null && String.IsNullOrWhiteSpace(text.Value)) continue;
            XElement child = node as XElement;
            if (child != null && child.Attributes().All(a => a.Name.LocalName == "class") && !child.Elements().Any() && String.IsNullOrWhiteSpace(child.Value)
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
            if (child != null) Visit(child, readings, result, depth + 1);
            else if (text != null && !(text is XCData)) FixText(text, readings, result);
        }
        foreach (XElement ruby in element.Elements(element.Name.Namespace + "ruby"))
        {
            if (!ruby.Elements().Any(e => e.Name.LocalName == "rt")) continue;
            TrimGap(ruby.PreviousNode as XText, BeforeRuby, result);
            TrimGap(ruby.NextNode as XText, AfterRuby, result);
        }
    }

    static bool IsBrokenLine(XElement br)
    {
        var left = br.PreviousNode as XText;
        var right = br.NextNode as XText;
        if (left == null || right == null || left is XCData || right is XCData) return false;
        return Regex.IsMatch(left.Value, "[" + Japanese + @"]\z") &&
               Regex.IsMatch(right.Value, @"^[ぁ-ゖ、。]");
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

    static void FixText(XText text, ReadingIndex readings, Result result)
    {
        string value = text.Value;
        XNamespace ns = text.Parent.Name.Namespace;
        int cursor = 0;
        var nodes = new List<XNode>();
        foreach (Match m in Inclusive.Matches(value))
        {
            string word = m.Groups["base"].Value, kana = m.Groups["reading"].Value;
            int start = m.Index;
            if (!m.Value.EndsWith("》", StringComparison.Ordinal))
            {
                if (!readings.IsReading(kana)) continue;
                int parts = kana.Count(c => c == 'の');
                while (parts-- > 0 && start > cursor && value[start - 1] == 'の')
                {
                    int p = start - 1;
                    while (p > cursor && Regex.IsMatch(value[p - 1].ToString(), Kanji)) p--;
                    if (p == start - 1) break;
                    start = p;
                }
                word = value.Substring(start, m.Index + word.Length - start);
                if (word.Length >= 5 && kana.Length < word.Length && word.IndexOf('の') < 0)
                {
                    int boundary = word.LastIndexOfAny(new[] { '県', '国', '市', '郡' }, word.Length - 2);
                    if (boundary >= 1 && boundary < word.Length - 1)
                    {
                        start += boundary + 1;
                        word = word.Substring(boundary + 1);
                    }
                    else continue;
                }
            }
            if (start > cursor) nodes.Add(new XText(CloseGaps(value.Substring(cursor, start - cursor), result)));
            nodes.Add(new XElement(ns + "ruby", word, new XElement(ns + "rt", kana)));
            result.Readings++;
            cursor = m.Index + m.Length;
        }
        if (cursor == 0)
        {
            string fixedText = CloseGaps(value, result);
            if (fixedText != value) text.Value = fixedText;
            return;
        }
        if (cursor < value.Length) nodes.Add(new XText(CloseGaps(value.Substring(cursor), result)));
        text.ReplaceWith(nodes);
    }

    static string CloseGaps(string value, Result result)
    {
        bool fragmented = value.Trim().Length > 5 && Regex.IsMatch(value, "[" + Japanese + "] [ぁ-ん] ["
            + Japanese + "]");
        return Gap.Replace(value, m => {
            if (!fragmented && m.Value == " " && "、。！？）」』".IndexOf(value[m.Index + 1]) < 0) return m.Value;
            result.Spacing++;
            return "";
        });
    }
}
