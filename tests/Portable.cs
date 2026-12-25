using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

class Portable
{
    [STAThread]
    static int Main(string[] args)
    {
        try { Run(args); return 0; }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static void Run(string[] args)
    {
        var expected = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Rebind.theme.txt");
        var resolver = typeof(MainWindow).GetMethod("ThemePath", BindingFlags.NonPublic | BindingFlags.Static);
        if (!String.Equals((string)resolver.Invoke(null, null), expected, StringComparison.OrdinalIgnoreCase))
            throw new Exception("The portable settings path is outside the app folder");

        var app = new Application();
        var window = new MainWindow(null);
        var theme = (Button)((FrameworkElement)window.Content).FindName("Theme");
        string original = args[0] == "dark" ? "Switch to light mode" : "Switch to dark mode";
        if ((string)theme.ToolTip != original) throw new Exception("Incorrect initial theme");
        if (args.Length > 1)
        {
            theme.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if ((string)theme.ToolTip == original) throw new Exception("Theme did not change");
        }
        if (args.Length > 2 && !File.Exists(Book.Clean(args[2]).Output))
            throw new Exception("Cleanup failed with read-only settings");
        app.Shutdown();
    }
}
