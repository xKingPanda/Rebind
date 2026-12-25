using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Collections.Generic;

public sealed class Result
{
    public string Output;
    public int Readings, Spacing, Chapters;
}

public static class Book
{
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

    public static Result Clean(string path)
    {
        path = Path.GetFullPath(path);
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (IsPageExtension(ext)) return HtmlBook.Clean(path);
        if (ext == ".fb2") return FictionBook.Clean(path);
        bool kindle = ext == ".azw3" || ext == ".azw" || ext == ".mobi";
        if (!kindle && ext != ".epub")
            throw new InvalidDataException("Choose an EPUB, FB2, HTML, HTM, XHTML, AZW, AZW3 or MOBI file.");
        string folder = Path.GetDirectoryName(path);
        string stage = Path.Combine(folder, ".rebind-" + Guid.NewGuid().ToString("N") + ".tmp");
        string converted = kindle ? Path.Combine(Path.GetTempPath(), "Rebind-" + Guid.NewGuid().ToString("N") + ".epub") : null;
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
            File.Delete(stage);
            if (kindle) File.Delete(converted);
        }
    }

    internal static Result SaveCopy(string path, string stage, string extension, Result result)
    {
        string stem = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + " (cleaned)");
        for (int n = 1; ; n++)
        {
            result.Output = stem + (n == 1 ? "" : " " + n) + extension;
            try { File.Move(stage, result.Output); return result; }
            catch (IOException) { if (!File.Exists(result.Output)) throw; }
        }
    }

    static void ConvertBook(string path, string dest)
    {
        string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Calibre2", "ebook-convert.exe");
        if (!File.Exists(exe)) throw new InvalidOperationException("Install Calibre in Program Files or drop an EPUB instead.");
        var info = new ProcessStartInfo(exe, "\"" + path + "\" \"" + dest + "\" --epub-version 3")
        { UseShellExecute = false, CreateNoWindow = true };
        using (var process = Process.Start(info))
        {
            process.WaitForExit();
            if (process.ExitCode != 0 || !File.Exists(dest))
                throw new InvalidDataException("Calibre could not convert this book. Try a DRM-free, reflowable copy.");
        }
    }

    static ZipArchive OpenBook(Stream file)
    {
        try { return new ZipArchive(file, ZipArchiveMode.Read); }
        catch (InvalidDataException ex)
        {
            throw new InvalidDataException("This EPUB is damaged. Try a fresh copy.", ex);
        }
    }

    static XDocument Metadata(ZipArchiveEntry entry)
    {
        try { return Parse(Read(entry)); }
        catch (XmlException ex)
        {
            throw new InvalidDataException("This EPUB has damaged metadata. Try a fresh copy.", ex);
        }
    }

    static void Verify(ZipArchive zip)
    {
        if (zip.Entries.Count > 50000 || zip.Entries.Sum(e => (decimal)e.Length) > 2147483648m)
            throw new InvalidDataException("This book exceeds the 2 GB or 50,000 file limit.");
        var names = new HashSet<string>();
        foreach (var item in zip.Entries)
        {
            var name = item.FullName;
            if (!names.Add(name) || name.StartsWith("/") || name.Contains("\\") || name.Split('/').Contains(".."))
                throw new InvalidDataException("This book contains duplicate or unsafe paths.");
        }
        if (names.Contains("META-INF/signatures.xml"))
            throw new InvalidDataException("Editing would invalidate the book's digital signature.");
        if (names.Contains("META-INF/encryption.xml"))
        {
            var rules = Metadata(zip.GetEntry("META-INF/encryption.xml"));
            if (rules.Descendants().Any(e => e.Name.LocalName == "EncryptedData" &&
                !e.Elements().Any(method => method.Name.LocalName == "EncryptionMethod")))
                throw new InvalidDataException("Unknown encryption method. Choose a DRM-free copy.");
            foreach (var method in rules.Descendants().Where(x => x.Name.LocalName == "EncryptionMethod"))
            {
                string value = (string)method.Attribute("Algorithm");
                if (value != "http://www.idpf.org/2008/embedding" && value != "http://ns.adobe.com/pdf/enc#RC")
                    throw new InvalidDataException("This book uses encryption. Choose a DRM-free copy.");
            }
        }
        if (!names.Contains("META-INF/container.xml")) throw new InvalidDataException("This file is missing the EPUB container.");
        var container = Metadata(zip.GetEntry("META-INF/container.xml"));
        var package = container.Descendants().FirstOrDefault(x => x.Name.LocalName == "rootfile");
        if (package == null || !names.Contains((string)package.Attribute("full-path")))
            throw new InvalidDataException("This EPUB is missing its package file.");
        if (Metadata(zip.GetEntry((string)package.Attribute("full-path"))).Root.Name.LocalName != "package")
            throw new InvalidDataException("This EPUB has an invalid package file. Try a fresh copy.");
    }

    static void CopyResource(Stream source, Stream dest, long remaining, byte[] buffer)
    {
        int n;
        while ((n = source.Read(buffer, 0, buffer.Length)) != 0)
        {
            remaining -= n;
            if (remaining < 0) throw new InvalidDataException("Unexpected resource size.");
            dest.Write(buffer, 0, n);
        }
        if (remaining != 0) throw new InvalidDataException("Incomplete resource.");
    }

    static byte[] Read(ZipArchiveEntry entry)
    {
        if (entry.Length > 32 * 1024 * 1024) throw new InvalidDataException("A chapter or style sheet exceeds 32 MB.");
        var data = new byte[(int)entry.Length];
        using (var stream = entry.Open())
        {
            int count;
            for (int i = 0; i < data.Length; i += count)
            {
                count = stream.Read(data, i, data.Length - i);
                if (count == 0) throw new InvalidDataException("Incomplete book file.");
            }
            if (stream.ReadByte() != -1) throw new InvalidDataException("Unexpected book file size.");
        }
        return data;
    }

    // .NET Framework deflates even NoCompression entries. EPUB requires the first entry stored verbatim.
    static void WriteMimeHeader(Stream stream)
    {
        var writer = new BinaryWriter(stream);
        writer.Write(0x04034b50);
        WriteMimeFields(writer);
        writer.Write(Encoding.ASCII.GetBytes("mimetypeapplication/epub+zip"));
    }

    static void WriteMimeFields(BinaryWriter writer)
    {
        writer.Write((ushort)20);
        writer.Write(0);
        writer.Write(0x00210000);
        writer.Write(0x2cab616f); // CRC32 of application/epub+zip
        writer.Write(20);
        writer.Write(20);
        writer.Write(8);
    }

    static void FinishDirectory(Stream stream)
    {
        const int endSize = 22, mimeRecordSize = 54;
        var reader = new BinaryReader(stream);
        var writer = new BinaryWriter(stream);
        stream.Position = stream.Length - endSize;
        if (reader.ReadUInt32() != 0x06054b50) throw new InvalidDataException("Invalid ZIP directory.");
        stream.Position += 6;
        int count = reader.ReadUInt16();
        int size = reader.ReadInt32();
        uint start = reader.ReadUInt32();
        if (size < 0 || size > 64 * 1024 * 1024 || (long)start + size + endSize != stream.Length)
            throw new InvalidDataException("Unsupported ZIP directory size.");
        stream.Position = start;
        byte[] directory = reader.ReadBytes(size);
        stream.Position = start;
        writer.Write(0x02014b50);
        writer.Write((ushort)20);
        WriteMimeFields(writer);
        writer.Write(new byte[14]);
        writer.Write(Encoding.ASCII.GetBytes("mimetype"));
        writer.Write(directory);
        writer.Write(0x06054b50);
        writer.Write(0);
        writer.Write((ushort)(count + 1));
        writer.Write((ushort)(count + 1));
        writer.Write(size + mimeRecordSize);
        writer.Write(start);
        writer.Write((ushort)0);
    }

    static XDocument Parse(byte[] data)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = null, MaxCharactersFromEntities = 65536 };
        using (var reader = XmlReader.Create(new MemoryStream(data), settings))
            return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }

    static bool IsPageExtension(string ext)
    {
        return ext == ".xhtml" || ext == ".html" || ext == ".htm";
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
        using (var buffer = new MemoryStream())
        {
            using (var writer = XmlWriter.Create(buffer, new XmlWriterSettings { Encoding = Utf8, OmitXmlDeclaration = doc.Declaration == null }))
                doc.Save(writer);
            var bytes = buffer.ToArray();
            Parse(bytes);
            return bytes;
        }
    }

    static string Style(string css, Result result)
    {
        return Regex.Replace(css, @"(?<=[{}]|^)([^{}]+)\{([^{}]*)\}", m => {
            var selectors = m.Groups[1].Value.Split(',');
            if (!selectors.All(s => Regex.IsMatch(s.Trim(), @"^(?:ruby(?:\s*>\s*|\s+))?(?:(?:rt|rb|ruby)(?:\.[\w-]+)*|\.(?:ruby|rt|rb|ruby-text|ruby-base|ruby-reading))$", RegexOptions.IgnoreCase))) return m.Value;
            string body = TextFix.RepairStyle(m.Groups[2].Value);
            if (body == m.Groups[2].Value) return m.Value;
            result.Readings++;
            return m.Groups[1].Value + "{" + body + "}";
        }, RegexOptions.None, TimeSpan.FromSeconds(2));
    }
}
