using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

public static partial class Book
{
    static Result CleanEpub(string path, bool kindle)
    {
        string folder = Path.GetDirectoryName(path);
        string stage = Path.Combine(folder, ".rebind-" + Guid.NewGuid().ToString("N") + ".tmp");
        string converted = kindle ? Path.Combine(App.Portable ? folder : Path.GetTempPath(), "Rebind-" + Guid.NewGuid().ToString("N") + ".epub") : null;
        var result = new Result();
        try
        {
            if (kindle) ConvertBook(path, converted);
            using (var file = File.OpenRead(kindle ? converted : path))
            using (var input = OpenBook(file))
            {
                Verify(input);
                var readings = new ReadingIndex();
                foreach (var page in input.Entries.Where(e => IsPageExtension(Path.GetExtension(e.Name).ToLowerInvariant())))
                    readings.Learn(Read(page));
                using (var stagedFile = new FileStream(stage, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                {
                    WriteMimeHeader(stagedFile);
                    var copyBuffer = new byte[81920];
                    using (var output = new ZipArchive(stagedFile, ZipArchiveMode.Create, true))
                    foreach (var entry in input.Entries)
                    {
                        if (entry.FullName == "mimetype") continue;
                        string type = Path.GetExtension(entry.Name).ToLowerInvariant();
                        if (IsPageExtension(type) || type == ".css")
                        {
                            byte[] data = Read(entry);
                            if (type == ".css")
                            {
                                try
                                {
                                    var css = Utf8.GetString(data);
                                    var fixedCss = Style(css, result);
                                    if (css != fixedCss) data = Utf8.GetBytes(fixedCss);
                                }
                                catch (DecoderFallbackException) { }
                            }
                            else data = Chapter(entry.FullName, data, readings, result);
                            using (var dest = output.CreateEntry(entry.FullName).Open()) dest.Write(data, 0, data.Length);
                        }
                        else
                        {
                            var copy = output.CreateEntry(entry.FullName);
                            if (entry.Name.Length > 0)
                                using (var source = entry.Open())
                                using (var dest = copy.Open()) CopyResource(source, dest, entry.Length, copyBuffer);
                        }
                    }
                    FinishDirectory(stagedFile);
                }
            }
            if (result.Chapters == 0) throw new InvalidDataException("No readable HTML chapters found. Try a reflowable EPUB.");
            if (!kindle && result.Readings + result.Spacing == 0) return result;
            using (var file = File.OpenRead(stage))
            using (var check = OpenBook(file)) Verify(check);
            return SaveCopy(path, stage, ".epub", result);
        }
        finally
        {
            try { File.Delete(stage); }
            finally { if (kindle) File.Delete(converted); }
        }
    }

    static void Verify(ZipArchive zip)
    {
        var names = VerifyArchive(zip);
        if (!names.Contains("META-INF/container.xml")) throw new InvalidDataException("This file is missing the EPUB container.");
        var container = Metadata(zip.GetEntry("META-INF/container.xml"));
        var package = container.Descendants().FirstOrDefault(x => x.Name.LocalName == "rootfile");
        if (package == null || !names.Contains((string)package.Attribute("full-path")))
            throw new InvalidDataException("This EPUB is missing its package file.");
        if (Metadata(zip.GetEntry((string)package.Attribute("full-path"))).Root.Name.LocalName != "package")
            throw new InvalidDataException("This EPUB has an invalid package file. Try a fresh copy.");
    }

    static byte[] Chapter(string name, byte[] data, ReadingIndex readings, Result result)
    {
        XDocument doc;
        try { doc = Parse(data); }
        catch (XmlException)
        {
            try
            {
                string xml = Regex.Replace(Utf8.GetString(data), @"&[A-Za-z][A-Za-z0-9]+;", m => {
                    string decoded = System.Net.WebUtility.HtmlDecode(m.Value);
                    return decoded.Length == 1 && decoded[0] > 127 ? "&#" + (int)decoded[0] + ";" : m.Value;
                });
                doc = Parse(Utf8.GetBytes(xml));
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Cannot parse " + name + ". Try converting the original to EPUB in Calibre first.", ex);
            }
        }
        int before = result.Readings + result.Spacing;
        result.Chapters++;
        TextFix.Apply(doc, readings, result);
        foreach (var style in doc.Descendants().Where(e => e.Name.LocalName == "style" && !e.HasElements &&
            !e.Ancestors().Any(a => a.Name.LocalName == "svg")))
        {
            string css = Style(style.Value, result);
            if (style.Value != css) style.Value = css;
        }
        if (before == result.Readings + result.Spacing) return data;
        return Serialize(doc);
    }
}
