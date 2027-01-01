using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

public partial class MainWindow : Window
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
              <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.52'/></Trigger>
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
        <TextBlock x:Name='BookName' TextAlignment='Center' TextTrimming='CharacterEllipsis' FontWeight='SemiBold'
                   Margin='0,5,0,0' Visibility='Collapsed' ToolTip='{Binding Text, RelativeSource={RelativeSource Self}}'/>
        <TextBlock x:Name='Detail' Text='Clean up EPUB, FB2 and HTML books.' Foreground='{DynamicResource Muted}' TextAlignment='Center' TextWrapping='Wrap' Margin='0,6,0,0' MaxHeight='64' TextTrimming='CharacterEllipsis'/>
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
              <Button DockPanel.Dock='Right' Content='Retry' Padding='10,6' Margin='8,0,0,0'
                      IsEnabled='{Binding AllowDrop, RelativeSource={RelativeSource AncestorType=Window}}'
                      AutomationProperties.Name='{Binding RetryName}' VerticalAlignment='Center' Tag='{Binding}' Visibility='{Binding RetryAction}'/>
              <Button DockPanel.Dock='Right' Content='Changes' Padding='9,6' Margin='5,0,0,0'
                      IsEnabled='{Binding AllowDrop, RelativeSource={RelativeSource AncestorType=Window}}'
                      Background='{DynamicResource DropHighlight}' Foreground='{DynamicResource Ink}'
                      AutomationProperties.Name='{Binding CompareName}' VerticalAlignment='Center' Tag='{Binding}' Visibility='{Binding CompareAction}'/>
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
        <Button x:Name='Reveal' Content='Show in folder' Padding='13,10' Visibility='Collapsed' Margin='0,0,7,0'/>
        <Button x:Name='Compare' Content='View changes' Padding='13,10' Margin='0,0,7,0' Visibility='Collapsed'
                Background='{DynamicResource DropHighlight}' Foreground='{DynamicResource Ink}'/>
        <Button x:Name='Retry' Content='Retry' Padding='18,10' Margin='0,0,8,0' Visibility='Collapsed'
                Background='{DynamicResource DropHighlight}' Foreground='{DynamicResource Ink}'/>
        <Button x:Name='Browse' Content='Choose books' ToolTip='Choose books (Ctrl+O)' AutomationProperties.AcceleratorKey='Ctrl+O' IsDefault='True'/>
      </StackPanel>
      <Button x:Name='StopBatch' Grid.Row='3' Content='Stop after this book' HorizontalAlignment='Center' Visibility='Collapsed' Margin='0,12,0,0'/>
    </Grid>
    <Grid x:Name='Comparison' Margin='20,15' Visibility='Collapsed'>
      <Grid.RowDefinitions>
        <RowDefinition Height='Auto'/>
        <RowDefinition Height='*'/>
        <RowDefinition Height='Auto'/>
      </Grid.RowDefinitions>
      <DockPanel Margin='0,0,0,9'>
        <TextBlock x:Name='Position' DockPanel.Dock='Right' VerticalAlignment='Center' Margin='10,0,0,0'
                   FontWeight='SemiBold' Foreground='{DynamicResource Muted}'/>
        <StackPanel>
          <TextBlock x:Name='Kind' FontSize='20' FontWeight='SemiBold'/>
          <TextBlock x:Name='ComparedBook' FontSize='13' Foreground='{DynamicResource Muted}' TextTrimming='CharacterEllipsis'
                     ToolTip='{Binding Text, RelativeSource={RelativeSource Self}}'/>
        </StackPanel>
      </DockPanel>
      <ScrollViewer x:Name='Passages' Grid.Row='1' VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'>
        <StackPanel>
          <Border Background='{DynamicResource Paper}' CornerRadius='9' Padding='14,8,14,10'>
            <StackPanel>
              <TextBlock Text='Original' FontSize='13' FontWeight='SemiBold' Foreground='{DynamicResource Muted}'/>
              <TextBlock x:Name='Before' FontSize='16' TextWrapping='Wrap' Margin='0,2,0,0'/>
            </StackPanel>
          </Border>
          <Border Background='{DynamicResource SavedPaper}' CornerRadius='9' Padding='14,8,14,10' Margin='0,7,0,0'>
            <StackPanel>
              <TextBlock Text='Cleaned copy' FontSize='13' FontWeight='SemiBold' Foreground='{DynamicResource Success}'/>
              <StackPanel HorizontalAlignment='Left' Margin='0,2,0,0'>
                <TextBlock x:Name='Kana' FontSize='13' Foreground='{DynamicResource Success}' TextAlignment='Center' TextWrapping='Wrap'/>
                <TextBlock x:Name='After' FontSize='16' TextWrapping='Wrap'/>
              </StackPanel>
            </StackPanel>
          </Border>
        </StackPanel>
      </ScrollViewer>
      <DockPanel Grid.Row='2' LastChildFill='False' Margin='0,10,0,0'>
        <Button x:Name='Back' Content='Back to results' ToolTip='Back to results (Esc)' Padding='13,8'
                AutomationProperties.AcceleratorKey='Esc' Background='{DynamicResource DropHighlight}' Foreground='{DynamicResource Ink}'/>
        <StackPanel x:Name='Pages' DockPanel.Dock='Right' Orientation='Horizontal'>
          <Button x:Name='Previous' Content='Previous' AutomationProperties.Name='Previous example' Padding='11,8'
                  Background='{DynamicResource DropHighlight}' Foreground='{DynamicResource Ink}' Margin='0,0,6,0'/>
          <Button x:Name='Next' Content='Next' AutomationProperties.Name='Next example' Padding='14,8'/>
        </StackPanel>
      </DockPanel>
    </Grid>
  </Grid>
  <StackPanel Grid.Row='2' Margin='2,20,0,0'>
    <TextBlock x:Name='Footer' HorizontalAlignment='Center' Text='Cleaned copies save beside your originals.' FontSize='13' Foreground='{DynamicResource Muted}'/>
  </StackPanel>
</Grid>";

    const string BookFilter = "Ebooks|*.epub;*.fb2;*.html;*.htm;*.xhtml" +
        "|EPUB|*.epub|FictionBook|*.fb2|HTML|*.html;*.htm;*.xhtml";
    const string AppName = "Rebind";

    Button compare, retry, back, next, previous;
    Grid panel, comparison;
    TextBlock bookName, footer;
    Button returnTo;
    BookRow inspected;
    int page;

    partial void ConfigureActions()
    {
        compare = (Button)root.FindName("Compare");
        retry = (Button)root.FindName("Retry");
        back = (Button)root.FindName("Back");
        next = (Button)root.FindName("Next");
        previous = (Button)root.FindName("Previous");
        panel = (Grid)root.FindName("Panel");
        comparison = (Grid)root.FindName("Comparison");
        bookName = (TextBlock)root.FindName("BookName");
        footer = (TextBlock)root.FindName("Footer");
        compare.Click += ShowOutput;
        retry.Click += delegate { Clean(new[] { (string)retry.Tag }); };
        back.Click += delegate { CloseExamples(); };
        next.Click += delegate { ShowExample(page + 1); };
        previous.Click += delegate { ShowExample(page - 1); };
        PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
            if (inspected == null) return;
            if (e.Key == Key.Escape) CloseExamples();
            else if (e.Key == Key.Right) ShowExample(page + 1);
            else if (e.Key == Key.Left) ShowExample(page - 1);
            else return;
            e.Handled = true;
        };
    }

    void ShowExample(int index)
    {
        var examples = inspected.Examples;
        if (index < 0 || index >= examples.Length) return;
        page = index;
        var item = examples[page];
        ((TextBlock)root.FindName("Kind")).Text = item.Title;
        ((TextBlock)root.FindName("ComparedBook")).Text = Path.GetFileName(inspected.Output);
        ((TextBlock)root.FindName("Position")).Text = String.Format("Example {0} of {1}", index + 1, examples.Length);
        ((TextBlock)root.FindName("Before")).Text = item.Before;
        var kana = (TextBlock)root.FindName("Kana");
        kana.Text = item.Reading;
        kana.Visibility = item.Reading == null ? Visibility.Collapsed : Visibility.Visible;
        var after = (TextBlock)root.FindName("After");
        after.Text = item.After;
        after.TextAlignment = item.Reading == null ? TextAlignment.Left : TextAlignment.Center;
        ((ScrollViewer)root.FindName("Passages")).ScrollToTop();
        ((StackPanel)root.FindName("Pages")).Visibility = examples.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
        bool atStart = previous.IsFocused && page == 0;
        bool atEnd = next.IsFocused && page + 1 == examples.Length;
        previous.IsEnabled = page > 0;
        next.IsEnabled = page + 1 < examples.Length;
        if (atStart) next.Focus();
        if (atEnd) previous.Focus();
        footer.Text = item.Reading == null ? "Examples from this cleanup. Your original is unchanged." :
            "Your reader controls how furigana appear.";
    }

    void CloseExamples()
    {
        if (inspected == null) return;
        comparison.Visibility = Visibility.Collapsed;
        panel.Visibility = Visibility.Visible;
        foreach (string name in new[] { "Before", "After", "Kana", "ComparedBook", "Kind", "Position" })
            ((TextBlock)root.FindName(name)).Text = "";
        footer.Text = "Cleaned copies save beside your originals.";
        inspected = null;
        returnTo.Focus();
        returnTo = null;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int SHParseDisplayName(string path, IntPtr context, out IntPtr item, uint flags, IntPtr attributes);

    [DllImport("shell32.dll", ExactSpelling = true)]
    static extern int SHOpenFolderAndSelectItems(IntPtr item, uint count, IntPtr children, uint flags);

    static async Task CheckSelection(string output)
    {
        // Explorer can finish opening a new view with an empty selection.
        // Never replace a choice the reader has already made.
        string parent = Path.GetDirectoryName(output);
        try
        {
            Type type = Type.GetTypeFromProgID("Shell.Application");
            if (type == null) return;
            dynamic shell = Activator.CreateInstance(type);
            foreach (int delay in new[] { 250, 500, 1000 })
            {
                await Task.Delay(delay);
                dynamic windows = shell.Windows();
                for (int i = 0; i < windows.Count; i++)
                {
                    dynamic window = windows.Item(i);
                    if (window == null) continue;
                    Uri location;
                    if (!Uri.TryCreate((string)window.LocationURL, UriKind.Absolute, out location) ||
                        !location.IsFile || !String.Equals(location.LocalPath, parent, StringComparison.OrdinalIgnoreCase)) continue;
                    dynamic view = window.Document;
                    if (view.SelectedItems().Count != 0) return;
                    dynamic item = view.Folder.ParseName(Path.GetFileName(output));
                    if (item == null || !String.Equals((string)item.Path, output, StringComparison.OrdinalIgnoreCase)) continue;
                    const int select = 1, ensureVisible = 8, focusItem = 16;
                    view.SelectItem(item, select | ensureVisible | focusItem);
                    if (view.SelectedItems().Count != 0) return;
                }
            }
        }
        catch (COMException) { } // The window may close during navigation.
        catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { } // A different shell view.
    }

    async void ShowOutput(object sender, RoutedEventArgs e)
    {
        var button = e.OriginalSource as Button;
        if (button == null || button.Tag == null) return;
        var row = button.Tag as BookRow;
        if (row != null)
        {
            if (!AllowDrop) return;
            if (row.Failed) { RetryBook(row); return; }
            inspected = row;
            returnTo = button;
            panel.Visibility = Visibility.Collapsed;
            comparison.Visibility = Visibility.Visible;
            ShowExample(0);
            back.Focus();
            return;
        }
        string output = (string)button.Tag;
        IntPtr item;
        if (SHParseDisplayName(output, IntPtr.Zero, out item, 0, IntPtr.Zero) == 0)
        {
            int status;
            try
            {
                // A zero child count selects the single absolute item in its parent folder.
                status = SHOpenFolderAndSelectItems(item, 0, IntPtr.Zero, 0);
            }
            finally { Marshal.FreeCoTaskMem(item); }
            if (status == 0)
            {
                await CheckSelection(output);
                return;
            }
        }
        MessageBox.Show(this, output, "Saved book");
    }

    static string Summary(Result result)
    {
        if (result.Spacing == 0 && result.Readings == 0) return "No changes found";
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
        public RepairExample[] Examples { get; private set; }
        public Visibility CompareAction { get { return Examples != null && Examples.Length > 0 ? Visibility.Visible : Visibility.Collapsed; } }
        public string CompareName { get { return "View changes to " + Name; } }
        public bool Saved { get { return Output != null; } }
        public bool Failed { get { return Error != null; } }
        public Visibility RetryAction
        {
            get
            {
                bool supported = Failed && BookFilter.Split('|')[1].Split(';').Any(pattern =>
                    Name.EndsWith(pattern.Substring(1), StringComparison.OrdinalIgnoreCase));
                return supported ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        public string RetryName { get { return "Retry " + Name; } }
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
                row.Examples = result.Examples.ToArray();
            }
            catch (FileNotFoundException) { row.Error = "The book moved or was deleted. Choose it again or restore it and retry."; }
            catch (DirectoryNotFoundException) { row.Error = "The folder is unavailable. Choose a local copy."; }
            catch (PathTooLongException) { row.Error = "Shorten the file name or move it to a folder with a shorter path."; }
            catch (UnauthorizedAccessException) { row.Error = "Choose a book in a folder where you can save files."; }
            catch (IOException) { row.Error = "Close the book in other apps and check the folder and available disk space."; }
            catch (Exception ex) { row.Error = ex.Message; }
            return row;
        }
    }

    async void RetryBook(BookRow previous)
    {
        int index = results.Items.IndexOf(previous);
        if (!AllowDrop || !previous.Failed || index < 0) return;
        AllowDrop = results.IsEnabled = browse.IsEnabled = false;
        detail.Text = "Retrying " + previous.Name;
        try
        {
            var updated = await Task.Run(() => BookRow.CleanFile(previous.FilePath, previous.Name));
            results.Items[index] = updated;
            results.SelectedIndex = index;
            results.ScrollIntoView(updated);
            var rows = results.Items.Cast<BookRow>();
            ShowTotals(results.Items.Count, rows.Count(r => r.Saved), rows.Count(r => r.Failed));
            detail.ToolTip = detail.Text;
        }
        finally
        {
            AllowDrop = results.IsEnabled = browse.IsEnabled = true;
            results.Focus();
        }
    }

    void ShowTotals(int completed, int saved, int failed)
    {
        detail.Text = String.Format("{0} saved  ·  {1} unchanged  ·  {2} failed", saved, completed - saved - failed, failed);
    }

    static string ResolveInput(string path)
    {
        try { return Path.GetFullPath(path); }
        catch (ArgumentException) { return path; }
        catch (NotSupportedException) { return path; }
        catch (IOException) { return path; }
        catch (System.Security.SecurityException) { return path; }
    }

    async void Clean(string[] files)
    {
        if (!AllowDrop || files.Length == 0) return;
        CloseExamples();
        bookName.Visibility = compare.Visibility = retry.Visibility = Visibility.Collapsed;
        compare.Tag = retry.Tag = null;
        compare.ClearValue(AutomationProperties.NameProperty);
        retry.ClearValue(AutomationProperties.NameProperty);
        bookName.Text = "";
        footer.Text = "Cleaned copies save beside your originals.";
        var paths = files.Select(ResolveInput).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        bool batch = paths.Length > 1;
        int saved = 0, failed = 0;
        AllowDrop = false;
        stopRequested = false;
        stop.IsEnabled = true;
        stop.Content = "Stop after this book";
        var actions = (StackPanel)root.FindName("Actions");
        var glyph = (System.Windows.Shapes.Path)root.FindName("Glyph");
        panel.VerticalAlignment = batch ? VerticalAlignment.Stretch : VerticalAlignment.Center;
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
                    bookName.Text = Path.GetFileName(row.Output);
                    bookName.Visibility = Visibility.Visible;
                    detail.Text = row.Fixes;
                    compare.Tag = row;
                    compare.Visibility = row.CompareAction;
                    AutomationProperties.SetName(compare, row.CompareName);
                    reveal.Tag = row.Output;
                    reveal.Visibility = Visibility.Visible;
                }
                else
                {
                    heading.Text = failed > 0 ? "Couldn’t clean this book" : "No changes found";
                    bookName.Text = name;
                    bookName.Visibility = Visibility.Visible;
                    detail.Text = row.Error ?? "No copy was needed. Your original is unchanged.";
                    if (row.RetryAction == Visibility.Visible)
                    {
                        retry.Tag = path;
                        AutomationProperties.SetName(retry, row.RetryName);
                        retry.Visibility = Visibility.Visible;
                    }
                    footer.Text = row.Failed ? "No copy was saved. Your original is unchanged." : "Drop another book here to continue.";
                }
            }
            if (batch)
            {
                int completed = results.Items.Count;
                heading.Text = stopRequested ? String.Format("Stopped after {0} of {1} books", completed, paths.Length)
                                             : "Finished " + paths.Length + " books";
                ShowTotals(completed, saved, failed);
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
            browse.Content = "Choose books";
            int padding = compare.Visibility == Visibility.Visible ? 10 : 19;
            browse.Padding = new Thickness(padding, 10, padding, 10);
            StyleActions();
            AllowDrop = true;
            if (IsActive && !results.IsKeyboardFocusWithin && !theme.IsKeyboardFocused)
                (reveal.IsVisible ? reveal : browse).Focus();
        }
    }
}
