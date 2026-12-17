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
        Console.WriteLine(result.Output);
    }
}
