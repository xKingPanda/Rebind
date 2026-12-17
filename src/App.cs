using System;
using System.Windows;
using System.Reflection;

[assembly: AssemblyTitle("Rebind")]
[assembly: AssemblyProduct("Rebind")]
[assembly: AssemblyDescription("English and Japanese ebook cleanup")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

static class App
{
    [STAThread]
    static void Main(string[] args)
    {
        new Application().Run(new MainWindow(args));
    }
}
