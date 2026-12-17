using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

public class MainWindow : Window
{
    const string Layout = @"
<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
      xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
      Margin='30,24,30,22'>
  <Grid.Resources>
    <Style TargetType='Button'>
      <Setter Property='Background' Value='#5546CF'/>
      <Setter Property='Foreground' Value='White'/>
      <Setter Property='FontWeight' Value='SemiBold'/>
      <Setter Property='Padding' Value='22,10'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}' CornerRadius='9'>
              <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter Property='Opacity' Value='.83'/></Trigger>
              <Trigger Property='IsPressed' Value='True'><Setter Property='Opacity' Value='.67'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Grid.Resources>
  <Grid.RowDefinitions>
    <RowDefinition Height='Auto'/>
    <RowDefinition Height='*'/>
    <RowDefinition Height='Auto'/>
  </Grid.RowDefinitions>
  <StackPanel Orientation='Horizontal' Margin='0,0,0,22'>
    <Border Width='38' Height='38' CornerRadius='11' Background='#5546CF'>
      <Canvas Width='24' Height='24'>
        <Path Fill='White' Data='M1,4 Q7,3 11,7 L11,21 Q7,17 1,18 Z'/>
        <Path Fill='#CBC6FF' Data='M13,7 Q17,3 23,4 L23,18 Q17,17 13,21 Z'/>
        <Path Fill='White' Data='M13,6 L18,1 L18,15 L13,20 Z'/>
      </Canvas>
    </Border>
    <TextBlock Text='Rebind' FontSize='24' FontWeight='Bold' Margin='11,0,0,1' VerticalAlignment='Center'/>
  </StackPanel>
  <Button x:Name='Theme' Width='38' Height='38' HorizontalAlignment='Right' Margin='0,0,0,22' Padding='0' Background='{DynamicResource Surface}'>
    <Path x:Name='ThemeIcon' Stroke='{DynamicResource Ink}' StrokeThickness='1.7' StrokeLineJoin='Round' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Stretch='Uniform' Width='19' Height='19'/>
  </Button>
  <Grid Grid.Row='1'>
    <Rectangle x:Name='Frame' RadiusX='18' RadiusY='18' Fill='{DynamicResource Surface}' Stroke='{DynamicResource Outline}' StrokeThickness='1.5' StrokeDashArray='4 3'/>
    <StackPanel VerticalAlignment='Center' Margin='19,12'>
      <Canvas x:Name='Art' Width='88' Height='78' HorizontalAlignment='Center' Margin='0,0,0,9'>
        <Ellipse Width='78' Height='76' Canvas.Left='4' Fill='#EBEAFF'/>
        <Path Fill='#B9B3FB' Data='M14,17 L45,10 Q51,9 52,15 L60,55 Q61,61 56,62 L25,69 Q20,70 19,65 L10,24 Q9,18 14,17 Z'/>
        <Path Stroke='#5546CF' Fill='White' StrokeThickness='2' StrokeLineJoin='Round'
          Data='M33,7 H56 L70,21 V59 Q70,65 64,65 H33 Q27,65 27,59 V13 Q27,7 33,7 Z'/>
        <Path Fill='#DAD6FF' Stroke='#5546CF' StrokeThickness='2' StrokeLineJoin='Round' Data='M56,7 V17 Q56,21 60,21 H70 Z'/>
        <Path Stroke='#A59DE8' StrokeThickness='3' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Data='M37,31 H59 M37,39 H55 M37,47 H48'/>
        <Ellipse Width='28' Height='28' Canvas.Left='55' Canvas.Top='46' Fill='#5546CF'/>
        <Path x:Name='Glyph' Stroke='White' StrokeThickness='2.3' StrokeLineJoin='Round' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Data='M63,60 H75 M69,54 V66'/>
      </Canvas>
      <TextBlock x:Name='Heading' Text='Drop a book here' TextAlignment='Center' FontSize='23' FontWeight='SemiBold'/>
      <TextBlock x:Name='Detail' Text='English and Japanese · EPUB, AZW, AZW3, MOBI' Foreground='{DynamicResource Muted}' TextAlignment='Center' TextWrapping='Wrap' Margin='0,6,0,0'/>
      <ProgressBar x:Name='Progress' Height='4' Width='190' Margin='0,24,0,8' Visibility='Collapsed' Foreground='#5546CF'/>
      <StackPanel x:Name='Actions' Orientation='Horizontal' HorizontalAlignment='Center' Margin='0,22,0,0'>
        <Button x:Name='Reveal' Content='Show in folder' Visibility='Collapsed' Margin='0,0,10,0'/>
        <Button x:Name='Browse' Content='Choose a book' IsDefault='True'/>
      </StackPanel>
    </StackPanel>
  </Grid>
  <StackPanel Grid.Row='2' Margin='2,20,0,0'>
    <TextBlock HorizontalAlignment='Center' Text='Your original stays untouched.' FontSize='13' Foreground='{DynamicResource Muted}'/>
  </StackPanel>
</Grid>";

    readonly Grid root = (Grid)XamlReader.Parse(Layout);
    readonly Button browse, reveal;
    readonly TextBlock heading, detail;
    readonly Button theme;
    bool dark;
    static readonly string ThemeFile = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Rebind", "theme.txt");
    readonly ProgressBar progress;
    string output;

    public MainWindow(string initialPath)
    {
        Title = "Rebind";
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
        reveal = (Button)root.FindName("Reveal");
        heading = (TextBlock)root.FindName("Heading");
        detail = (TextBlock)root.FindName("Detail");
        theme = (Button)root.FindName("Theme");
        if (Application.Current != null)
            try { dark = File.Exists(ThemeFile) && File.ReadAllText(ThemeFile) == "dark"; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        SourceInitialized += delegate { SetTitleBar(); };
        ApplyTheme();
        theme.Click += delegate {
            dark = !dark;
            ApplyTheme();
            if (Application.Current == null) return;
            try {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ThemeFile));
                File.WriteAllText(ThemeFile, dark ? "dark" : "light");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        };
        progress = (ProgressBar)root.FindName("Progress");
        browse.Click += delegate {
            var dialog = new OpenFileDialog { Title = "Choose a book", Filter = "Ebooks|*.epub;*.azw;*.azw3;*.mobi" };
            if (dialog.ShowDialog(this) == true) Clean(dialog.FileName);
        };
        reveal.Click += delegate {
            try { Process.Start("explorer.exe", "/select,\"" + output + "\""); }
            catch { MessageBox.Show(this, output, "Saved EPUB"); }
        };
        AllowDrop = true;
        var frame = (System.Windows.Shapes.Rectangle)root.FindName("Frame");
        DragOver += delegate(object sender, DragEventArgs e) {
            bool accepted = e.Data.GetDataPresent(DataFormats.FileDrop);
            if (accepted) frame.Fill = ColorBrush(dark ? "#39345C" : "#E8E5FF");
            e.Effects = accepted ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
        DragLeave += delegate { frame.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Surface"); };
        Drop += delegate(object sender, DragEventArgs e) {
            frame.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Surface");
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length == 1) Clean(files[0]);
            else MessageBox.Show(this, "Drop one book at a time.", Title);
        };
        if (!String.IsNullOrEmpty(initialPath)) Loaded += delegate { Clean(initialPath); };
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
        Resources["Muted"] = ColorBrush(dark ? "#BEBED6" : "#60617A");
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

    static string Summary(Result result)
    {
        if (result.Spacing == 0 && result.Readings == 0) return "Converted to EPUB";
        var fixes = new System.Collections.Generic.List<string>();
        if (result.Spacing > 0) fixes.Add(result.Spacing + (result.Spacing == 1 ? " spacing fix" : " spacing fixes"));
        if (result.Readings > 0) fixes.Add(result.Readings + (result.Readings == 1 ? " furigana fix" : " furigana fixes"));
        return String.Join("  ·  ", fixes);
    }

    async void Clean(string path)
    {
        if (!AllowDrop) return;
        AllowDrop = false;
        var actions = (StackPanel)root.FindName("Actions");
        var glyph = (System.Windows.Shapes.Path)root.FindName("Glyph");
        actions.Visibility = reveal.Visibility = Visibility.Collapsed;
        progress.Visibility = Visibility.Visible;
        progress.IsIndeterminate = true;
        heading.Text = "Cleaning your book";
        glyph.Data = Geometry.Parse("M63,60 H75 M69,54 V66");
        detail.MaxHeight = 64;
        detail.TextTrimming = TextTrimming.CharacterEllipsis;
        detail.ToolTip = null;
        try
        {
            detail.Text = Path.GetFileName(path);
            var result = await Task.Run(() => Book.Clean(path));
            output = result.Output;
            heading.Text = output == null ? "No changes found" : "Your EPUB is ready";
            detail.Text = output == null ? "No matching issues found. Your file is unchanged."
                : Path.GetFileName(output) + "\n" + Summary(result);
            if (output != null) reveal.Visibility = Visibility.Visible;
            glyph.Data = Geometry.Parse("M63,60 L67,64 L75,56");
        }
        catch (Exception ex)
        {
            heading.Text = "Couldn’t clean this book";
            detail.Text = ex.Message;
            glyph.Data = Geometry.Parse("M69,54 V61 M69,65 V66");
        }
        finally
        {
            detail.ToolTip = detail.Text;
            progress.IsIndeterminate = false;
            progress.Visibility = Visibility.Collapsed;
            actions.Visibility = Visibility.Visible;
            browse.Content = "Choose another book";
            StyleActions();
            AllowDrop = true;
        }
    }
}
