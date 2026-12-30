using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;

static class FictionBook
{
    static readonly XNamespace Fb = "http://www.gribuser.ru/xml/fictionbook/2.0";

    static XDocument Load(string path)
    {
        var settings = new XmlReaderSettings {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 64000000
        };
        try
        {
            using (var file = File.OpenRead(path))
            using (var reader = XmlReader.Create(file, settings))
            {
                var doc = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
                if (doc.Root.Name != Fb + "FictionBook" || !doc.Root.Elements(Fb + "body").Any())
                    throw new InvalidDataException("Choose a FictionBook 2 (.fb2) file with a book body.");
                return doc;
            }
        }
        catch (XmlException ex)
        {
            throw new InvalidDataException("Cannot read this FB2. Choose a valid, uncompressed FictionBook 2 file under 64 million characters.", ex);
        }
    }

    public static Result Clean(string path)
    {
        var doc = Load(path);
        var result = new Result();
        if ((string)doc.Root.Attribute(XNamespace.Xml + "space") == "preserve") return result;
        var language = (string)doc.Root.Attribute(XNamespace.Xml + "lang")
            ?? (string)doc.Root.Elements(Fb + "description").Elements(Fb + "title-info")
            .Elements(Fb + "lang").FirstOrDefault() ?? "";
        foreach (var body in doc.Root.Elements(Fb + "body"))
        {
            result.Chapters++;
            Visit(body, language.Trim(), false, result, 0);
        }
        if (result.Spacing == 0) return result;

        string stage = Path.Combine(Path.GetDirectoryName(path), ".rebind-" + Guid.NewGuid().ToString("N") + ".tmp");
        var file = new FileStream(stage, FileMode.CreateNew, FileAccess.Write);
        try
        {
            using (file)
            using (var writer = XmlWriter.Create(file, new XmlWriterSettings {
                Encoding = new UTF8Encoding(false, true), NewLineHandling = NewLineHandling.Entitize
            })) doc.Save(writer);
            if (!XNode.DeepEquals(doc.Root, Load(stage).Root))
                throw new InvalidDataException("Could not verify the cleaned FB2 copy.");
            return Book.SaveCopy(path, stage, ".fb2", result);
        }
        finally { File.Delete(stage); }
    }

    // Only descend through prose containers and inline formatting defined by FB2.
    static void Visit(XElement element, string language, bool prose, Result result, int depth)
    {
        if (depth > 256) throw new InvalidDataException("This FB2 has too many nested elements.");
        if (element.Name.Namespace != Fb || (string)element.Attribute(XNamespace.Xml + "space") == "preserve") return;
        switch (element.Name.LocalName)
        {
            case "body": case "section": case "cite": break;
            case "p": prose = true; break;
            case "emphasis": case "strong": case "strikethrough": break;
            default: return;
        }
        language = ((string)element.Attribute(XNamespace.Xml + "lang") ?? language).Split('-')[0].ToLowerInvariant();
        foreach (var node in element.Nodes())
        {
            var child = node as XElement;
            if (child != null) Visit(child, language, prose, result, depth + 1);
            var text = node as XText;
            if (!prose || text == null || text is XCData) continue;
            string before = text.Value;
            if (language == "en" || language == "") TextFix.FixEnglishSpacing(text, result);
            if (language == "ja" || language == "") text.Value = TextFix.CloseGaps(text.Value, result);
            result.Remember(before, text.Value);
        }
    }
}
