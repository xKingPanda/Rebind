. "$PSScriptRoot\check.ps1"
$window=[MainWindow]::new($null)
$root=$window.Content
$size=[Windows.Size]::new(528,441)
function Save-View($name) {
 $root.Measure($size)
 $root.Arrange([Windows.Rect]::new($size))
 $root.UpdateLayout()
 $image=[Windows.Media.Imaging.RenderTargetBitmap]::new(528,441,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bg=[Windows.Media.DrawingVisual]::new()
 $dc=$bg.RenderOpen()
 $dc.DrawRectangle($window.Background,$null,[Windows.Rect]::new($size))
 $dc.Close()
 $image.Render($bg)
 $image.Render($root)
 $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
 $stream=[IO.File]::Create("$dir\$name.png")
 $png.Save($stream)
 $stream.Dispose()
}
function Test-Drop($file,$expected) {
 $data=[Windows.DataObject]::new()
 $data.SetData([Windows.DataFormats]::FileDrop,[string[]]@($file))
 $event=[Windows.DragEventArgs].GetConstructors(52)[0].Invoke(@($data,[Windows.DragDropKeyStates]::None,[Windows.DragDropEffects]::Copy,$window,[Windows.Point]::new(0,0)))
 $event.RoutedEvent=[Windows.DragDrop]::DropEvent
 [Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new($window.Dispatcher))
 $window.RaiseEvent($event)
 $end=[datetime]::Now.AddSeconds(10)
 while (!$window.AllowDrop -and [datetime]::Now -lt $end) {
   $window.Dispatcher.Invoke([Windows.Threading.DispatcherPriority]::Background,[action]{})
   Start-Sleep -Milliseconds 10
 }
 $title=$root.FindName("Heading").Text
 "$title | "+$root.FindName("Detail").Text
 if ($title -notlike $expected) {throw "Unexpected window state"}
}
Save-View home
$toggle=$root.FindName("Theme")
$toggle.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
if ($window.Background.Color.R -gt 50) {throw "Theme"}
Save-View dark
Test-Drop "$dir\bad.txt" "Couldn*"
Test-Drop $path "Your EPUB is ready"
Save-View done
$toggle.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
if ($window.Background.Color.R -lt 200) {throw "Light"}
Test-Drop $r.Output "No changes found"
$window.Close()
