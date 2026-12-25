using System;
using System.Windows;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("Rebind")]
[assembly: AssemblyProduct("Rebind")]
[assembly: AssemblyDescription("English and Japanese ebook cleanup")]
[assembly: AssemblyCompany("DemonTech")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]

static class App
{
    [DllImport("kernel32.dll", ExactSpelling = true)]
    static extern int GetCurrentPackageFullName(ref uint length, IntPtr name);

    internal static bool Portable
    {
        get
        {
            const int NoPackage = 15700;
            uint length = 0;
            return GetCurrentPackageFullName(ref length, IntPtr.Zero) == NoPackage;
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        new Application().Run(new MainWindow(args));
    }
}

public partial class MainWindow
{
    static partial void ChooseThemeFile(ref string path)
    {
        if (App.Portable)
            path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(App).Assembly.Location), "Rebind.theme.txt");
    }
}
