. "$PSScriptRoot\check.ps1"
$window=[MainWindow]::new($null)
$root=$window.Content
$filter = [MainWindow].GetField('BookFilter','NonPublic,Static').GetRawConstantValue().Split('|')
if ($filter.Count -ne 8 -or $filter[1] -ne ($filter[3,5,7] -join ';')) {throw 'Inconsistent book filters'}
$size=[Windows.Size]::new(528,441)
function Save-View($name) {
 $root.Measure($size)
 $root.Arrange([Windows.Rect]::new($size))
 $root.UpdateLayout()
 $image=[Windows.Media.Imaging.RenderTargetBitmap]::new($size.Width,$size.Height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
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
function Invoke-Button($button) {
 if (!$button.IsEnabled -or $button.Visibility -ne 'Visible') {throw "Action unavailable $($button.Name)"}
 $button.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
}
function Test-Example($before,$after,$reading='') {
 if ($root.FindName('Comparison').Visibility -ne 'Visible' -or
     $root.FindName('Before').Text -cne $before -or $root.FindName('After').Text -cne $after -or
     $root.FindName('Kana').Text -cne $reading) {throw 'Unexpected repair example'}
}
function Test-Drop($file,$expected,[switch]$StopEarly) {
 $data=[Windows.DataObject]::new()
 $data.SetData([Windows.DataFormats]::FileDrop,[string[]]@($file))
 $event=[Windows.DragEventArgs].GetConstructors(52)[0].Invoke(@($data,[Windows.DragDropKeyStates]::None,[Windows.DragDropEffects]::Copy,$window,[Windows.Point]::new(0,0)))
 $event.RoutedEvent=[Windows.DragDrop]::DropEvent
 [Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new($window.Dispatcher))
 $window.RaiseEvent($event)
 if ($StopEarly) {
  $stop=$root.FindName('StopBatch')
  if ($stop.Visibility -ne 'Visible' -or !$stop.IsEnabled) {throw 'Cannot stop batch'}
  $stop.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
 }
 Wait-Cleanup $expected
 if ($root.FindName('StopBatch').Visibility -ne 'Collapsed') {throw 'Stop button left visible'}
}
function Test-ExistingCopies($sample,$cleaned) {
 $folder=(New-Item -ItemType Directory "$dir\existing-copies").FullName
 $original="$folder\Sample.epub"
 Copy-Item -LiteralPath $sample -Destination $original
 $page=Read-Page $cleaned page.xhtml
 foreach ($suffix in '', ' 2') {
  $existing="$folder\Sample (cleaned)$suffix.epub"
  Copy-Item -LiteralPath $cleaned -Destination $existing
  $zip=[IO.Compression.ZipFile]::Open($existing,'Update')
  try {
   $zip.GetEntry('page.xhtml').Delete()
   Add-Page page.xhtml ($page.Replace('</body>',"<p>Reader edit$suffix</p></body>"))
  } finally { $zip.Dispose() }
 }
 $before=Get-ChildItem -LiteralPath $folder -File | Get-FileHash
 if (($before.Hash | Sort-Object -Unique).Count -ne 3) {throw 'Expected three distinct input books'}

 Test-Drop $original 'Your EPUB is ready'
 foreach ($book in $before) {
  if ((Get-FileHash -LiteralPath $book.Path).Hash -ne $book.Hash) {throw "Changed existing book: $($book.Path)"}
 }
 $output="$folder\Sample (cleaned) 3.epub"
 if ((Read-Page $output mimetype) -cne 'application/epub+zip' -or
     (Read-Page $output page.xhtml) -cnotlike '*<ruby>東京<rt>とうきょう</rt></ruby>*') {throw 'Invalid third cleaned EPUB'}
 if (@(Get-ChildItem -LiteralPath $folder -Force).Count -ne 4) {throw 'Unexpected files after repeated cleanup'}
 $button=$root.FindName('Reveal')
 if ($button.Visibility -ne 'Visible' -or $button.Tag -ne $output) {throw 'Show in folder must target the third copy'}
 'PASS existing cleaned copies preserved'
}
function Wait-Cleanup($expected) {
 $end=[datetime]::Now.AddSeconds(10)
 while (!$window.AllowDrop -and [datetime]::Now -lt $end) {
   $window.Dispatcher.Invoke([Windows.Threading.DispatcherPriority]::Background,[action]{})
   Start-Sleep -Milliseconds 10
 }
 $title=$root.FindName("Heading").Text
 "$title | "+$root.FindName("Detail").Text
 if (!$window.AllowDrop -or $title -notlike $expected) {throw "Unexpected window state"}
}
Save-View home
if (![Windows.Input.ApplicationCommands]::Open.CanExecute($null,$window)) {throw 'Open shortcut unavailable'}
$toggle=$root.FindName("Theme")
$toggle.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
if ($window.Background.Color.R -gt 50) {throw "Theme"}
Save-View dark
. "$PSScriptRoot\fictionbook.ps1"
. "$PSScriptRoot\html.ps1"
. "$PSScriptRoot\lines.ps1"
if (Test-Path "$PSScriptRoot\Sample.epub") {
 Copy-Item "$PSScriptRoot\Sample.epub" $dir
 Test-Drop "$dir\Sample.epub" 'Your EPUB is ready'
 $copy="$dir\Sample (cleaned).epub"
 if ($root.FindName('Reveal').Tag -ne $copy -or (Read-Page $copy page.xhtml) -notlike '*<ruby>東京<rt>とうきょう</rt></ruby>*') {throw 'Reviewer sample output'}
 if ((Get-FileHash "$dir\Sample.epub").Hash -ne (Get-FileHash "$PSScriptRoot\Sample.epub").Hash) {throw 'Reviewer sample changed'}
 $savedHash=(Get-FileHash $copy).Hash
 Save-View sample
 Invoke-Button $root.FindName('Compare')
 Test-Example "The   train left Tokyo ,`n and the city slipped away ." 'The train left Tokyo, and the city slipped away.'
 if ($root.FindName('Previous').IsEnabled -or $root.FindName('Position').Text -ne 'Example 1 of 2') {throw 'Unexpected first example'}
 Save-View english
 Invoke-Button $root.FindName('Next')
 Test-Example '｜東京《とうきょう》' '東京' 'とうきょう'
 if ($root.FindName('Next').IsEnabled) {throw 'Unexpected next example'}
 Save-View furigana-dark
 Invoke-Button $toggle
 Save-View furigana
 Invoke-Button $root.FindName('Previous')
 Save-View english-light
 Invoke-Button $root.FindName('Back')
 Save-View sample-light
 . "$PSScriptRoot\keys.ps1"
 if ($root.FindName('Before').Text -or $root.FindName('Compare').Visibility -ne 'Visible' -or
     $root.FindName('Reveal').Tag -ne $copy -or (Get-FileHash $copy).Hash -ne $savedHash) {throw 'Comparison modified the result'}
 & {
   $size=[Windows.Size]::new(456,431)
   Save-View small
   $panel=$root.FindName('Panel')
   foreach ($name in 'Reveal','Compare','Browse') {
     $button=$root.FindName($name)
     $left=$button.TranslatePoint([Windows.Point]::new(0,0),$panel).X
     if ($left -lt 0 -or $left+$button.ActualWidth -gt $panel.ActualWidth) {throw "Clipped $name"}
   }
   Invoke-Button $root.FindName('Compare')
   Save-View small-example
 }
 Invoke-Button $toggle
 Test-Drop $copy 'No changes found'
 if ($root.FindName('Comparison').Visibility -ne 'Collapsed' -or $root.FindName('Compare').Tag -or
     $root.FindName('Compare').Visibility -ne 'Collapsed' -or $root.FindName('After').Text) {throw 'Stale example'}
 Save-View unchanged
 if ([Windows.Automation.AutomationProperties]::GetName($root.FindName('Compare')) -or
     $root.FindName('ComparedBook').Text -or $root.FindName('Position').Text) {throw 'Previous book details retained'}
 'PASS saved comparison, themes, minimum width, return and replacement'
 if (Test-Path "$dir\Sample (cleaned) (cleaned).epub") {throw 'Sample second pass'}
 'PASS reviewer sample'
 Test-ExistingCopies "$dir\Sample.epub" $copy
}
Test-Drop "$dir\bad.txt" "Couldn*"
if ($root.FindName('Retry').Visibility -ne 'Collapsed') {throw 'Unsupported type offered retry'}
Test-Drop "$dir\missing.epub" "Couldn*"
if ($root.FindName('Detail').Text -notlike '*Choose it again*') {throw 'Missing file guidance'}
Save-View failed
Copy-Item $path "$dir\missing.epub"
Invoke-Button $root.FindName('Retry')
Wait-Cleanup 'Your EPUB is ready'
if ($root.FindName('Reveal').Tag -ne "$dir\missing (cleaned).epub" -or $root.FindName('Retry').Tag) {throw 'Wrong retry target'}
'PASS single file retry after restoring a missing book'
if ([Windows.Automation.AutomationProperties]::GetName($root.FindName('Retry'))) {throw 'Previous retry label retained'}
& {
 $size=[Windows.Size]::new(456,431)
 $htmlFile="$dir\The view from the train window on a very long journey through the mountains.html"
 $intro='The winter train went on. '*12
 $tail=' through the mountains.'*10
 [IO.File]::WriteAllText($htmlFile,"<html><body><p>$intro&amp; the  sky<br>turned blue .$tail</p></body></html>")
 Test-Drop $htmlFile 'Your HTML is ready'
 Save-View long-name
 Invoke-Button $root.FindName('Compare')
 Save-View long-example
 $original=$root.FindName('Before').Text
 $saved=$root.FindName('After').Text
 if (!$original.Contains("& the  sky`nturned blue .") -or !$saved.Contains('& the sky turned blue.') -or
     $original.Length -gt 180 -or $saved.Length -gt 180 -or !$original.StartsWith('…') -or !$saved.EndsWith('…')) {
    throw 'Long example lost the repair or the excerpt boundary'
 }
 if ($root.FindName('Pages').Visibility -ne 'Collapsed') {throw 'Pagination on a single example'}
 $edge="$dir\threshold.html"
 $sentence=('The train '*17)+'went  home.'
 [IO.File]::WriteAllText($edge,"<html><body><p>$sentence</p></body></html>")
 Test-Drop $edge 'Your HTML is ready'
 Invoke-Button $root.FindName('Compare')
 $excerpt=$root.FindName('Before').Text
 if (!$excerpt.StartsWith('…') -or !$excerpt.EndsWith('went  home.') -or
     $excerpt.Replace('went  home.','went home.') -cne $root.FindName('After').Text) {throw 'Mismatched excerpt boundaries'}
 $fb="$dir\comparison.fb2"
 [IO.File]::WriteAllText($fb,'<FictionBook xmlns="http://www.gribuser.ru/xml/fictionbook/2.0"><body><section><p>The  train arrived .</p></section></body></FictionBook>')
 Test-Drop $fb 'Your FB2 is ready'
 Invoke-Button $root.FindName('Compare')
 Test-Example 'The  train arrived .' 'The train arrived.'
 $marked="$dir\markers.epub"
 Copy-Item $anchors $marked
 Test-Drop $marked 'Your EPUB is ready'
 Invoke-Button $root.FindName('Compare')
 Test-Example '森もり' '森' 'もり'
 Invoke-Button $root.FindName('Back')
 $inline="$dir\inline.epub"
 Copy-Item $anchors $inline
 $zip=[IO.Compression.ZipFile]::Open($inline,'Update')
 try {
  $zip.GetEntry('multiline.xhtml').Delete()
  Add-Page multiline.xhtml '<html><body><p><em>Early  train .</em> <code>Leave  this .</code></p></body></html>'
 } finally { $zip.Dispose() }
 Test-Drop $inline 'Your EPUB is ready'
 Invoke-Button $root.FindName('Compare')
 Test-Example 'Early  train .' 'Early train.'
 Invoke-Button $root.FindName('Back')
 $adjacent="$dir\adjacent.epub"
 Copy-Item $anchors $adjacent
 $zip=[IO.Compression.ZipFile]::Open($adjacent,'Update')
 try {
  $zip.GetEntry('multiline.xhtml').Delete()
  Add-Page multiline.xhtml '<html lang="ja"><body><p><ruby>空<rt>そら</rt></ruby> 朝  早く <ruby>雲<rt>くも</rt></ruby></p></body></html>'
 } finally { $zip.Dispose() }
 Test-Drop $adjacent 'Your EPUB is ready'
 Invoke-Button $root.FindName('Compare')
 Test-Example ' 朝  早く ' '朝早く'
 if (!(Read-Page $root.FindName('Reveal').Tag multiline.xhtml).Contains('</ruby>朝早く<ruby>')) {throw 'Example differs from saved text'}
 Invoke-Button $root.FindName('Back')
 'PASS long names, bounded HTML, FB2 and anchor examples'
}
Test-Drop $path "Your EPUB is ready"
Save-View done
$first="$dir\The Secret Garden.epub"
$last="$dir\雪国.epub"
$broken="$dir\Damaged.epub"
Copy-Item $path $first
Copy-Item $path $last
Set-Content $broken 'invalid'
$files=@($first,$broken,$r.Output,$last,$first)
Test-Drop $files 'Finished 4 books'
$list=$root.FindName('Results')
if ($root.FindName('Detail').Text -ne '2 saved  ·  1 unchanged  ·  1 failed' -or $list.Items.Count -ne 4) {throw 'Batch totals'}
if ($list.Items[1].Status -notlike 'Failed*' -or $list.Items[2].Status -ne 'No changes found') {throw 'Batch statuses'}
if ($list.Items[1].Status -notlike '*damaged*' -or $list.Items[0].AccessibleName -notlike '*Secret Garden*Saved*') {throw 'Result descriptions'}
foreach ($i in 0,3) {
 $expected=$files[$i] -replace '\.epub$',' (cleaned).epub'
 if ($list.Items[$i].Output -ne $expected -or (Read-Page $expected a.xhtml) -cne $html) {throw 'Batch output'}
 if ((Get-FileHash $files[$i]).Hash -ne $hash) {throw 'Original changed'}
}
if (Test-Path "$dir\The Secret Garden (cleaned) 2.epub") {throw 'Duplicate output'}
Save-View batch
function Find-Button($element,$caption) {
 if ($element -is [Windows.Controls.Button] -and (!$caption -or $element.Content -eq $caption)) {return $element}
 for ($i=0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($element); $i++) {
  $button=Find-Button ([Windows.Media.VisualTreeHelper]::GetChild($element,$i)) $caption
  if ($button) {return $button}
 }
}
foreach ($index in 0..3) {
 $list.ScrollIntoView($list.Items[$index])
 $root.UpdateLayout()
 $button=Find-Button ($list.ItemContainerGenerator.ContainerFromIndex($index))
 if (!$button) {throw "Missing button for row $index"}
 if ($index -in 0,3) {
  if ($button.Visibility -ne 'Visible' -or $button.Tag -ne $list.Items[$index].Output) {throw 'Wrong folder target'}
 } elseif ($button.Visibility -ne 'Collapsed') {throw 'Unexpected folder button'}
 $changes=Find-Button ($list.ItemContainerGenerator.ContainerFromIndex($index)) 'Changes'
 if ($index -in 0,3) {
  Invoke-Button $changes
  if ($root.FindName('ComparedBook').Text -ne (Split-Path $list.Items[$index].Output -Leaf)) {throw 'Comparison for the wrong book'}
  Invoke-Button $root.FindName('Back')
 } elseif ($changes.Visibility -ne 'Collapsed') {throw 'Unexpected comparison button'}
}
'PASS batch comparisons stay with the saved book'
$toggle.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
if ($window.Background.Color.R -lt 200) {throw "Light"}
& {
 $list.ScrollIntoView($list.Items[1])
 $root.UpdateLayout()
 $retry=Find-Button ($list.ItemContainerGenerator.ContainerFromIndex(1)) 'Retry'
 if (!$retry -or $retry.Visibility -ne 'Visible') {throw 'Retry missing'}
 $existing=$list.Items[0]
 Copy-Item $first $broken -Force
 $retry.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
 Wait-Cleanup 'Finished 4 books'
 if (!$list.Items[1].Saved -or $list.Items[0] -ne $existing -or $root.FindName('Detail').Text -notlike '3 saved*0 failed') {throw 'Retry did not replace just the failed row'}
 Set-Content $broken 'invalid'
 'PASS retry only failed book'
}
Test-Drop @($broken,$first,$last) 'Stopped after 1 of 3 books' -StopEarly
if ($list.Items.Count -ne 1 -or $root.FindName('Detail').Text -ne '0 saved  ·  0 unchanged  ·  1 failed' -or (Test-Path "$dir\The Secret Garden (cleaned) 2.epub")) {throw 'Unexpected work after stop'}
Test-Drop $r.Output "No changes found"
if ($list.Items.Count -or $list.Visibility -ne 'Collapsed' -or $root.FindName('Reveal').Visibility -ne 'Collapsed') {throw 'Stale batch results'}
$window.Close()
$window=[MainWindow]::new([string[]]@($broken,$anchors))
$root=$window.Content
$filter = [MainWindow].GetField('BookFilter','NonPublic,Static').GetRawConstantValue().Split('|')
if ($filter.Count -ne 8 -or $filter[1] -ne ($filter[3,5,7] -join ';')) {throw 'Inconsistent book filters'}
$window.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.FrameworkElement]::LoadedEvent))
Wait-Cleanup 'Finished 2 books'
if ($root.FindName('Detail').Text -ne '1 saved  ·  0 unchanged  ·  1 failed') {throw 'Startup batch'}
$window.Close()

$folder=(New-Item -ItemType Directory "$dir\aliases").FullName
$other=(New-Item -ItemType Directory "$folder\other").FullName
Copy-Item -LiteralPath $path -Destination "$folder\Book.epub"
Copy-Item -LiteralPath $anchors -Destination "$other\Book.epub"
Set-Content -LiteralPath "$folder\Book (cleaned).epub" -Value 'Earlier edit'
$before=Get-ChildItem -LiteralPath $folder -File -Recurse | Get-FileHash
$window=[MainWindow]::new([string[]]@("$folder\.\Book.epub","$folder\Book.epub","$other\..\Book.epub","bad|name.epub","$other\Book.epub"))
$root=$window.Content
$window.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.FrameworkElement]::LoadedEvent))
Wait-Cleanup 'Finished 3 books'
$rows=$root.FindName('Results').Items
if ($rows[0].Output -ne "$folder\Book (cleaned) 2.epub" -or !$rows[1].Failed -or
    $rows[2].Output -ne "$other\Book (cleaned).epub" -or
    @(Get-ChildItem -LiteralPath $folder -File -Recurse -Force).Count -ne 5) {throw 'Unexpected outputs for equivalent paths'}
foreach ($book in $before) {
 if ((Get-FileHash -LiteralPath $book.Path).Hash -ne $book.Hash) {throw 'Startup changed an existing book'}
}
$window.Close()
'PASS equivalent startup paths, separate same-name books, invalid input and earlier copies'
