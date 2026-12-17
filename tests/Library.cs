using System;
using System.IO;
class Library
{
    static int Main(string[] args)
    {
        Result r = Book.Clean(args[0]);
        if (r.Output != null && Book.Clean(r.Output).Output != null) throw new InvalidDataException("Second pass changed the book.");
        Console.WriteLine("{0},{1},{2}", r.Chapters, r.Readings, r.Spacing);
        return 0;
    }
}
