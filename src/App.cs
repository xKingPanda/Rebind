using System;
using System.Windows;
using System.Reflection;

[assembly: AssemblyTitle("Rebind")]
[assembly: AssemblyProduct("Rebind")]
[assembly: AssemblyDescription("Japanese EPUB text and furigana cleanup")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

static class App
{
    [STAThread]
    static void Main(string[] args)
    {
        new Application().Run(new MainWindow(args.Length == 1 ? args[0] : null));
    }
}
