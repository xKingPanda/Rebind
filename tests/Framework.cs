using System;
using System.IO;
class Framework
{
    static void Main(string[] args)
    {
        var result = Book.Clean(args[0]);
        if (File.ReadAllBytes(result.Output)[8] != 0 || result.Readings < 1 || result.Spacing < 1)
            throw new Exception("Incorrect EPUB output");
        if (Book.Clean(result.Output).Output != null) throw new Exception("Unexpected second pass changes");
        var bytes = File.ReadAllBytes(args[0]);
        int name = System.Text.Encoding.ASCII.GetString(bytes).LastIndexOf("c.css", StringComparison.Ordinal);
        bytes[name - 22] = 1; // Central directory reports a one-byte stylesheet.
        string broken = Path.Combine(Path.GetDirectoryName(args[0]), "short-css.epub");
        File.WriteAllBytes(broken, bytes);
        try { Book.Clean(broken); throw new Exception("Accepted truncated stylesheet"); }
        catch (InvalidDataException) { }
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        Console.WriteLine(result.Output);
    }
}
