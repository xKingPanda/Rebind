using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

public partial class MainWindow : Window
{
    partial void ConfigureActions();

    readonly Grid root = (Grid)XamlReader.Parse(Layout);
    readonly Button browse, reveal, stop;
    bool stopRequested;
    readonly TextBlock heading, detail;
    readonly Button theme;
    bool dark;
    static partial void ChooseThemeFile(ref string path);

    static string ThemePath()
    {
        string path = null;
        ChooseThemeFile(ref path);
        return path ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName, "theme.txt");
    }
    readonly ProgressBar progress;
    readonly ListBox results;

    public MainWindow(string[] initialPaths)
    {
        Title = AppName;
        Width = 544;
        Height = 480;
        MinWidth = 472;
        MinHeight = 470;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        Content = root;
        browse = (Button)root.FindName("Browse");
        stop = (Button)root.FindName("StopBatch");
        stop.Click += delegate {
            stopRequested = true;
            stop.IsEnabled = false;
            stop.Content = "Stopping after this book…";
        };
        reveal = (Button)root.FindName("Reveal");
        heading = (TextBlock)root.FindName("Heading");
        detail = (TextBlock)root.FindName("Detail");
        theme = (Button)root.FindName("Theme");
        string themeFile = Application.Current == null ? null : ThemePath();
        if (themeFile != null)
            try { dark = File.Exists(themeFile) && File.ReadAllText(themeFile) == "dark"; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        SourceInitialized += delegate { SetTitleBar(); };
        ApplyTheme();
        theme.Click += delegate {
            dark = !dark;
            ApplyTheme();
            if (themeFile == null) return;
            try {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(themeFile));
                File.WriteAllText(themeFile, dark ? "dark" : "light");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        };
        progress = (ProgressBar)root.FindName("Progress");
        browse.Click += delegate { ChooseBooks(); };
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Open,
            delegate { ChooseBooks(); }, delegate(object sender, CanExecuteRoutedEventArgs e) { e.CanExecute = AllowDrop; }));
        Loaded += delegate { browse.Focus(); };
        results = (ListBox)root.FindName("Results");
        results.AddHandler(Button.ClickEvent, new RoutedEventHandler(ShowOutput));
        reveal.Click += ShowOutput;
        ConfigureActions();
        AllowDrop = true;
        var frame = (System.Windows.Shapes.Rectangle)root.FindName("Frame");
        DragOver += delegate(object sender, DragEventArgs e) {
            bool accepted = e.Data.GetDataPresent(DataFormats.FileDrop);
            if (accepted) frame.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "DropHighlight");
            e.Effects = accepted ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
        DragLeave += delegate { frame.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Surface"); };
        Drop += delegate(object sender, DragEventArgs e) {
            frame.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Surface");
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null) Clean(files);
        };
        if (initialPaths != null && initialPaths.Length > 0) Loaded += delegate { Clean(initialPaths); };
    }

    void ChooseBooks()
    {
        if (!AllowDrop) return;
        var dialog = new OpenFileDialog { Title = "Choose books", Multiselect = true, Filter = BookFilter };
        if (dialog.ShowDialog(this) == true) Clean(dialog.FileNames);
    }

    static Brush ColorBrush(string hex)
    {
        return (Brush)new BrushConverter().ConvertFromString(hex);
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);

    void SetTitleBar()
    {
        var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        int value = dark ? 1 : 0;
        if (handle != IntPtr.Zero) DwmSetWindowAttribute(handle, 20, ref value, sizeof(int));
    }

    void ApplyTheme()
    {
        SetTitleBar();
        Background = ColorBrush(dark ? "#16161F" : "#FFFFFF");
        Resources["Ink"] = Foreground = ColorBrush(dark ? "#F5F4FF" : "#21223A");
        Resources["Surface"] = ColorBrush(dark ? "#222232" : "#F7F7FF");
        Resources["Paper"] = Background;
        Resources["SavedPaper"] = ColorBrush(dark ? "#183B38" : "#E0F5EF");
        Resources["DropHighlight"] = ColorBrush(dark ? "#39345C" : "#E8E5FF");
        Resources["Muted"] = ColorBrush(dark ? "#BEBED6" : "#60617A");
        Resources["Success"] = ColorBrush(dark ? "#83DFC3" : "#176453");
        Resources["Failure"] = ColorBrush(dark ? "#FFACA9" : "#AA2B35");
        Resources["Outline"] = ColorBrush(dark ? "#8077C2" : "#A9A4E4");
        theme.ToolTip = dark ? "Switch to light mode" : "Switch to dark mode";
        System.Windows.Automation.AutomationProperties.SetName(theme, (string)theme.ToolTip);
        ((System.Windows.Shapes.Path)root.FindName("ThemeIcon")).Data = Geometry.Parse(dark
            ? "M7 12 A5 5 0 1 1 17 12 A5 5 0 1 1 7 12 M12 1 V4 M12 20 V23 M1 12 H4 M20 12 H23 M4 4 L6 6 M18 18 L20 20 M4 20 L6 18 M18 6 L20 4"
            : "M20 15 A9 9 0 0 1 9 4 A9 9 0 1 0 20 15 Z");
        StyleActions();
    }

    void StyleActions()
    {
        bool secondary = reveal.Visibility == Visibility.Visible;
        browse.Background = ColorBrush(secondary ? (dark ? "#383653" : "#E6E3FF") : "#5546CF");
        browse.Foreground = secondary ? Foreground : Brushes.White;
    }

}
