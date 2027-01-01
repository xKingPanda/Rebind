using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

// Copy markup verbatim. Only edit text and bare line breaks inside known prose containers.
static class HtmlBook
{
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Token = new Regex(
        @"\G(?:(?<text>[^<]+)|<!--[\s\S]*?-->|<!\[CDATA\[[\s\S]*?\]\]>|<\?xml\s[^<>]*\?>|<!doctype\s+html[^<>[\]]*>" +
        @"|</(?<end>[a-z][\w:.-]*)\s*>|<(?<start>[a-z][\w:.-]*)(?<attrs>(?:\s+[\w:.-]+(?:\s*=\s*(?:""[^""]*""|'[^']*'|[^\s""'=<>]+))?)*)\s*(?<empty>/?)>)",
        Options, TimeSpan.FromSeconds(2));
    static readonly Regex Attribute = new Regex(@"\s+([\w:.-]+)(?:\s*=\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)'|(?<value>[^\s""'=<>]+)))?", Options);
    static readonly Regex BareBreak = new Regex(@"\G<br\s*/?>([^<]+)", Options);
    static readonly Regex XmlBreak = new Regex(@"\G<br\s*/>([^<]+)", RegexOptions.CultureInvariant);
    static readonly HashSet<string> Void = new HashSet<string>(
        "area base br col embed hr img input link meta param source track wbr".Split(' '));
    static readonly HashSet<string> Containers = new HashSet<string>(
        "html body main article section div blockquote aside p em strong b i a span small".Split(' '));

    struct Scope
    {
        public string Name, Language;
        public bool Skip, Body, Prose;
    }

    static InvalidDataException Unsupported()
    {
        return new InvalidDataException("Choose a UTF-8 HTML page with explicit html and body tags and balanced elements.");
    }

    public static Result Clean(string path)
    {
        string source;
        using (var file = File.OpenRead(path))
        {
            if (file.Length > 32000000) throw new InvalidDataException("Choose an HTML page under 32 MB.");
            try
            {
                using (var reader = new BinaryReader(file))
                    source = Utf8.GetString(reader.ReadBytes((int)file.Length));
            }
            catch (DecoderFallbackException) { throw Unsupported(); }
        }
        bool xml = Path.GetExtension(path).Equals(".xhtml", StringComparison.OrdinalIgnoreCase);
        if (source.IndexOf('\0') >= 0) throw Unsupported();
        if (xml) Validate(source);
        var result = new Result { Chapters = 1 };
        string output;
        try { output = Rewrite(source, xml, result); }
        catch (RegexMatchTimeoutException) { throw Unsupported(); }
        if (result.Spacing == 0) return result;
        if (xml) Validate(output);
        string stage = Path.Combine(Path.GetDirectoryName(path), ".rebind-" + Guid.NewGuid().ToString("N") + ".tmp");
        var stream = new FileStream(stage, FileMode.CreateNew, FileAccess.Write);
        try
        {
            using (stream)
            using (var writer = new StreamWriter(stream, Utf8)) writer.Write(output);
            return Book.SaveCopy(path, stage, Path.GetExtension(path), result);
        }
        finally { File.Delete(stage); }
    }

    static void Validate(string source)
    {
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
            using (var reader = XmlReader.Create(new StringReader(source.TrimStart('\ufeff')), settings))
                while (reader.Read()) { }
        }
        catch (XmlException) { throw Unsupported(); }
    }

    static string Rewrite(string source, bool xml, Result result)
    {
        var output = new StringBuilder(source.Length);
        var parents = new Stack<Scope>();
        var scope = new Scope { Language = "" };
        bool root = false, body = false;
        for (int i = 0; i < source.Length; )
        {
            Match token = Token.Match(source, i);
            if (!token.Success) throw Unsupported();
            i += token.Length;
            if (token.Groups["text"].Success)
            {
                if (scope.Name == null && token.Value.TrimStart('\ufeff').Trim().Length != 0) throw Unsupported();
                if (scope.Body && !scope.Skip && scope.Prose && (scope.Language == "" || scope.Language == "en" || scope.Language == "ja"))
                {
                    var lines = new List<XText> { new XText(token.Value) };
                    var breaks = new List<Match>();
                    while (scope.Name == "p" && i - token.Index < 65536)
                    {
                        Match br = (xml ? XmlBreak : BareBreak).Match(source, i);
                        if (!br.Success) break;
                        lines.Add(new XText(br.Groups[1].Value));
                        breaks.Add(br);
                        i += br.Length;
                    }
                    int spacing = result.Spacing;
                    bool english = scope.Language != "ja";
                    if (breaks.Count > 0) TextFix.JoinLines(lines, english, result);
                    for (int part = 0; part < lines.Count; part++)
                    {
                        var text = lines[part];
                        int start = part == 0 ? token.Index : breaks[part - 1].Groups[1].Index;
                        if (part > 0) output.Append(source, breaks[part - 1].Index, start - breaks[part - 1].Index);
                        if (english) TextFix.FixEnglishSpacing(text, result);
                        string cleaned = scope.Language == "en" ? text.Value : TextFix.CloseGaps(text.Value, result);
                        output.Append(cleaned);
                        while (part < breaks.Count && lines[part + 1].Value.Length == 0) part++;
                        int end = part < breaks.Count ? breaks[part].Index : i;
                        if (result.HasRoom && result.Spacing != spacing && end - start <= RepairExample.MaxParagraph)
                        {
                            string before = Regex.Replace(source.Substring(start, end - start), @"<br\s*/?>", "\n", Options);
                            result.Remember(System.Net.WebUtility.HtmlDecode(before), System.Net.WebUtility.HtmlDecode(cleaned));
                        }
                    }
                    continue;
                }
            }
            output.Append(token.Value);
            if (token.Groups["end"].Success)
            {
                if (scope.Name != token.Groups["end"].Value.ToLowerInvariant()) throw Unsupported();
                scope = parents.Pop();
            }
            if (!token.Groups["start"].Success)
            {
                if (token.Value.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) &&
                    Regex.IsMatch(token.Value, @"encoding\s*=(?!\s*[""']utf-?8[""'])", Options)) throw Unsupported();
                continue;
            }
            string name = token.Groups["start"].Value.ToLowerInvariant();
            if (scope.Name == null && name != "html") throw Unsupported();
            if (name == "html")
            {
                if (root) throw Unsupported();
                root = true;
            }
            if (name == "body")
            {
                if (body || scope.Name != "html") throw Unsupported();
                body = true;
            }
            if (name == "meta" || name == "html")
            {
                foreach (Match attr in Attribute.Matches(token.Groups["attrs"].Value))
                {
                    string key = attr.Groups[1].Value.ToLowerInvariant();
                    string value = attr.Groups["value"].Value;
                    if (key == "charset" && !Regex.IsMatch(value, @"^utf-?8$", Options)) throw Unsupported();
                    if (key == "content" && Regex.IsMatch(value, @"charset\s*=(?!\s*utf-?8\b)", Options)) throw Unsupported();
                    if (key == "xmlns" && value != "http://www.w3.org/1999/xhtml") throw Unsupported();
                }
            }
            if ((xml && token.Groups["empty"].Length > 0) || (!xml && Void.Contains(name))) continue;
            if (parents.Count >= 256 || name == "plaintext") throw Unsupported();
            parents.Push(scope);
            scope.Name = name;
            scope.Body |= name == "body";
            scope.Skip |= !Containers.Contains(name);
            scope.Prose |= name == "p";
            foreach (Match attr in Attribute.Matches(token.Groups["attrs"].Value))
            {
                string value = attr.Groups["value"].Value;
                switch (attr.Groups[1].Value.ToLowerInvariant())
                {
                    case "lang": case "xml:lang": scope.Language = value.Split('-')[0].ToLowerInvariant(); break;
                    case "xml:space": case "style": case "contenteditable": scope.Skip = true; break;
                    case "class": scope.Skip |= Regex.IsMatch(value, @"\b(poem|poetry|verse|stanza|lyrics|haiku|tanka|list|code)\b", Options); break;
                }
            }
            if (!xml && Regex.IsMatch(name, "^(script|style|title|textarea|iframe|noembed|noframes|xmp)$"))
            {
                var end = new Regex("</" + name + @"\s*>", Options).Match(source, i);
                if (!end.Success) throw Unsupported();
                // Nested script markers in escaped HTML can change which closing tag is effective.
                if (name == "script" && source.IndexOf("<script", i, end.Index - i, StringComparison.OrdinalIgnoreCase) >= 0)
                    throw Unsupported();
                output.Append(source, i, end.Index - i);
                i = end.Index;
            }
        }
        if (!body || parents.Count != 0) throw Unsupported();
        return output.ToString();
    }
}
