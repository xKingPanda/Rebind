using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
            <Grid>
              <Border Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}' CornerRadius='9'>
                <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
              </Border>
              <Border x:Name='FocusRing' Margin='-3' BorderBrush='{DynamicResource Ink}' BorderThickness='2'
                      CornerRadius='12' Visibility='Hidden' IsHitTestVisible='False'/>
            </Grid>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter Property='Opacity' Value='.83'/></Trigger>
              <Trigger Property='IsPressed' Value='True'><Setter Property='Opacity' Value='.67'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='FocusRing' Property='Visibility' Value='Visible'/></Trigger>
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
    <Grid Margin='19,16' VerticalAlignment='Center' x:Name='Panel'>
      <Grid.RowDefinitions>
        <RowDefinition Height='Auto'/>
        <RowDefinition Height='Auto'/>
        <RowDefinition Height='*'/>
        <RowDefinition Height='Auto'/>
      </Grid.RowDefinitions>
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
      <StackPanel Grid.Row='1'>
        <TextBlock x:Name='Heading' Text='Drop books here' TextAlignment='Center' FontSize='23' FontWeight='SemiBold'/>
        <TextBlock x:Name='Detail' Text='Clean up EPUB, FB2 and HTML books.&#10;AZW, AZW3 and MOBI require Calibre.' Foreground='{DynamicResource Muted}' TextAlignment='Center' TextWrapping='Wrap' Margin='0,6,0,0' MaxHeight='64' TextTrimming='CharacterEllipsis'/>
        <ProgressBar x:Name='Progress' AutomationProperties.Name='Books processed' Height='4' Width='190' Margin='0,14,0,8' Visibility='Collapsed' Foreground='#5546CF'/>
      </StackPanel>
      <ListBox x:Name='Results' Grid.Row='2' Margin='0,12,0,0' Visibility='Collapsed'
               Background='Transparent' BorderThickness='0' Foreground='{DynamicResource Ink}'
               AutomationProperties.Name='Book results' HorizontalContentAlignment='Stretch' ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
        <ListBox.ItemContainerStyle>
          <Style TargetType='ListBoxItem'>
            <Setter Property='AutomationProperties.Name' Value='{Binding AccessibleName}'/>
            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
            <Setter Property='Template'>
              <Setter.Value>
                <ControlTemplate TargetType='ListBoxItem'>
                  <Border x:Name='Row' CornerRadius='8' Background='Transparent' BorderThickness='1' Padding='3,1'>
                    <ContentPresenter/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property='IsSelected' Value='True'><Setter TargetName='Row' Property='Background' Value='{DynamicResource DropHighlight}'/></Trigger>
                    <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Row' Property='BorderBrush' Value='{DynamicResource Ink}'/></Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>
        </ListBox.ItemContainerStyle>
        <ListBox.ItemTemplate>
          <DataTemplate>
            <DockPanel Margin='4,5' ToolTip='{Binding FilePath}'>
              <Button DockPanel.Dock='Right' Content='Show in folder' Padding='10,6' Margin='8,0,0,0'
                      AutomationProperties.Name='{Binding RevealName}' VerticalAlignment='Center' Tag='{Binding Output}' Visibility='{Binding Action}'/>
              <StackPanel>
                <TextBlock Text='{Binding Name}' FontWeight='SemiBold' TextTrimming='CharacterEllipsis'/>
                <TextBlock Text='{Binding Status}' FontSize='13' TextWrapping='Wrap'>
                  <TextBlock.Style>
                    <Style TargetType='TextBlock'>
                      <Setter Property='Foreground' Value='{DynamicResource Muted}'/>
                      <Style.Triggers>
                        <DataTrigger Binding='{Binding Saved}' Value='True'><Setter Property='Foreground' Value='{DynamicResource Success}'/></DataTrigger>
                        <DataTrigger Binding='{Binding Failed}' Value='True'><Setter Property='Foreground' Value='{DynamicResource Failure}'/></DataTrigger>
                      </Style.Triggers>
                    </Style>
                  </TextBlock.Style>
                </TextBlock>
              </StackPanel>
            </DockPanel>
          </DataTemplate>
        </ListBox.ItemTemplate>
      </ListBox>
      <StackPanel Grid.Row='3' x:Name='Actions' Orientation='Horizontal' HorizontalAlignment='Center' Margin='0,16,0,0'>
        <Button x:Name='Reveal' Content='Show in folder' Visibility='Collapsed' Margin='0,0,10,0'/>
        <Button x:Name='Browse' Content='Choose books' ToolTip='Choose books (Ctrl+O)' AutomationProperties.AcceleratorKey='Ctrl+O' IsDefault='True'/>
      </StackPanel>
      <Button x:Name='StopBatch' Grid.Row='3' Content='Stop after this book' HorizontalAlignment='Center' Visibility='Collapsed' Margin='0,12,0,0'/>
    </Grid>
  </Grid>
  <StackPanel Grid.Row='2' Margin='2,20,0,0'>
    <TextBlock HorizontalAlignment='Center' Text='Cleaned copies save beside your originals.' FontSize='13' Foreground='{DynamicResource Muted}'/>
  </StackPanel>
</Grid>";

    readonly Grid root = (Grid)XamlReader.Parse(Layout);
    readonly Button browse, reveal, stop;
    bool stopRequested;
    readonly TextBlock heading, detail;
    readonly Button theme;
    bool dark;
    static readonly string ThemeFile = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Rebind", "theme.txt");
    readonly ProgressBar progress;
    readonly ListBox results;

    public MainWindow(string[] initialPaths)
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
        browse.Click += delegate { ChooseBooks(); };
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Open,
            delegate { ChooseBooks(); }, delegate(object sender, CanExecuteRoutedEventArgs e) { e.CanExecute = AllowDrop; }));
        Loaded += delegate { browse.Focus(); };
        results = (ListBox)root.FindName("Results");
        results.AddHandler(Button.ClickEvent, new RoutedEventHandler(ShowOutput));
        reveal.Click += ShowOutput;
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
        var dialog = new OpenFileDialog { Title = "Choose books", Multiselect = true, Filter = "Ebooks|*.epub;*.fb2;*.html;*.htm;*.xhtml;*.azw;*.azw3;*.mobi" };
        if (dialog.ShowDialog(this) == true) Clean(dialog.FileNames);
    }

    void ShowOutput(object sender, RoutedEventArgs e)
    {
        var button = e.OriginalSource as Button;
        if (button == null || button.Tag == null) return;
        string output = (string)button.Tag;
        try { Process.Start("explorer.exe", "/select,\"" + output + "\""); }
        catch (System.ComponentModel.Win32Exception) { MessageBox.Show(this, output, "Saved book"); }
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

    static string Summary(Result result)
    {
        if (result.Spacing == 0 && result.Readings == 0) return "Converted to EPUB";
        var fixes = new System.Collections.Generic.List<string>();
        if (result.Spacing > 0) fixes.Add(result.Spacing + (result.Spacing == 1 ? " spacing fix" : " spacing fixes"));
        if (result.Readings > 0) fixes.Add(result.Readings + (result.Readings == 1 ? " furigana fix" : " furigana fixes"));
        return String.Join("  ·  ", fixes);
    }

    sealed class BookRow
    {
        public string FilePath { get; private set; }
        public string Name { get; private set; }
        public string Output { get; private set; }
        public string Error { get; private set; }
        public string Fixes { get; private set; }
        public bool Saved { get { return Output != null; } }
        public bool Failed { get { return Error != null; } }
        public string AccessibleName { get { return Name + ". " + Status; } }
        public string RevealName { get { return "Show cleaned copy of " + Name + " in folder"; } }
        public Visibility Action { get { return Output == null ? Visibility.Collapsed : Visibility.Visible; } }
        public string Status
        {
            get
            {
                if (Error != null) return "Failed · " + Error;
                return Output == null ? "No changes found" : "Saved · " + Fixes;
            }
        }

        public static BookRow CleanFile(string path, string name)
        {
            var row = new BookRow { FilePath = path, Name = name };
            try
            {
                var result = Book.Clean(path);
                if (result.Output == null) return row;
                row.FilePath = row.Output = result.Output;
                row.Fixes = Summary(result);
            }
            catch (FileNotFoundException) { row.Error = "The book moved or was deleted. Choose it again."; }
            catch (DirectoryNotFoundException) { row.Error = "The folder is unavailable. Choose a local copy."; }
            catch (PathTooLongException) { row.Error = "Shorten the file name or move it to a folder with a shorter path."; }
            catch (UnauthorizedAccessException) { row.Error = "Choose a book in a folder where you can save files."; }
            catch (IOException) { row.Error = "Close the book in other apps and check the folder and available disk space."; }
            catch (Exception ex) { row.Error = ex.Message; }
            return row;
        }
    }

    async void Clean(string[] files)
    {
        if (!AllowDrop || files.Length == 0) return;
        var paths = files.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        bool batch = paths.Length > 1;
        int saved = 0, failed = 0;
        AllowDrop = false;
        stopRequested = false;
        stop.IsEnabled = true;
        stop.Content = "Stop after this book";
        var actions = (StackPanel)root.FindName("Actions");
        var glyph = (System.Windows.Shapes.Path)root.FindName("Glyph");
        ((Grid)root.FindName("Panel")).VerticalAlignment = batch ? VerticalAlignment.Stretch : VerticalAlignment.Center;
        ((Canvas)root.FindName("Art")).Visibility = batch ? Visibility.Collapsed : Visibility.Visible;
        results.Items.Clear();
        results.Visibility = batch ? Visibility.Visible : Visibility.Collapsed;
        actions.Visibility = reveal.Visibility = Visibility.Collapsed;
        reveal.Tag = null;
        progress.Visibility = Visibility.Visible;
        progress.IsIndeterminate = !batch;
        progress.Maximum = paths.Length;
        progress.Value = 0;
        glyph.Data = Geometry.Parse("M63,60 H75 M69,54 V66");
        detail.ToolTip = null;
        try
        {
            for (int i = 0; i < paths.Length; i++)
            {
                if (stopRequested) break;
                stop.Visibility = i + 1 < paths.Length ? Visibility.Visible : Visibility.Collapsed;
                string path = paths[i];
                heading.Text = batch ? String.Format("Cleaning book {0} of {1}", i + 1, paths.Length) : "Cleaning your book";
                string name;
                try { name = Path.GetFileName(path); }
                catch (ArgumentException) { name = path; }
                detail.Text = name;
                var row = await Task.Run(() => BookRow.CleanFile(path, name));
                if (row.Output != null) saved++;
                if (row.Error != null) failed++;
                progress.Value = i + 1;
                if (batch)
                {
                    results.Items.Add(row);
                    results.ScrollIntoView(row);
                }
                else if (row.Output != null)
                {
                    heading.Text = "Your " + Path.GetExtension(row.Output).Substring(1).ToUpperInvariant() + " is ready";
                    detail.Text = Path.GetFileName(row.Output) + "\n" + row.Fixes;
                    reveal.Tag = row.Output;
                    reveal.Visibility = Visibility.Visible;
                }
                else
                {
                    heading.Text = failed > 0 ? "Couldn’t clean this book" : "No changes found";
                    detail.Text = row.Error ?? "No matching issues found. Your file is unchanged.";
                }
            }
            if (batch)
            {
                int completed = results.Items.Count;
                heading.Text = stopRequested ? String.Format("Stopped after {0} of {1} books", completed, paths.Length)
                                             : "Finished " + paths.Length + " books";
                detail.Text = String.Format("{0} saved  ·  {1} unchanged  ·  {2} failed", saved, completed - saved - failed, failed);
                results.ScrollIntoView(results.Items[0]);
            }
            glyph.Data = Geometry.Parse(failed > 0 ? "M69,54 V61 M69,65 V66" : "M63,60 L67,64 L75,56");
        }
        finally
        {
            detail.ToolTip = detail.Text;
            progress.IsIndeterminate = false;
            progress.Visibility = Visibility.Collapsed;
            stop.Visibility = Visibility.Collapsed;
            actions.Visibility = Visibility.Visible;
            browse.Content = "Choose more books";
            StyleActions();
            AllowDrop = true;
            if (IsActive && !results.IsKeyboardFocusWithin && !theme.IsKeyboardFocused)
                (reveal.IsVisible ? reveal : browse).Focus();
        }
    }
}
