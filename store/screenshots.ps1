using namespace System.Windows
using namespace System.Windows.Media
using namespace System.Windows.Media.Imaging

#requires -Version 7.4
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase

function Write-StoreScreenshot($Name, $Title, $Caption, $Left, $Right) {
    $visual = [DrawingVisual]::new()
    $dc = $visual.RenderOpen()
    $paper = [LinearGradientBrush]::new([ColorConverter]::ConvertFromString('#F6F5FF'),
        [ColorConverter]::ConvertFromString('#DAD8F6'), 90.0)
    $dc.DrawRectangle($paper, $null, [Rect]::new(0, 0, 1366, 768))

    function Draw-Caption($Text, $Size, $Weight, $Color, $Top) {
        $face = [Typeface]::new([FontFamily]::new('Segoe UI Variable Display, Segoe UI'),
            [FontStyles]::Normal, $Weight, [FontStretches]::Normal)
        $ink = [SolidColorBrush]::new([ColorConverter]::ConvertFromString($Color))
        $line = [FormattedText]::new($Text, [cultureinfo]'en-US', [FlowDirection]::LeftToRight,
            $face, $Size, $ink, 1.0)
        $dc.DrawText($line, [Point]::new(683 - $line.Width / 2, $Top))
    }
    Draw-Caption $Title 54 ([FontWeights]::SemiBold) '#201D42' 51
    Draw-Caption $Caption 26 ([FontWeights]::Normal) '#514F75' 135

    $x = 131
    foreach ($capture in $Left, $Right) {
        $path = (Resolve-Path "$PSScriptRoot\..\docs\$capture.png").Path
        $image = [BitmapFrame]::Create([uri]$path, [BitmapCreateOptions]::IgnoreImageCache, [BitmapCacheOption]::OnLoad)
        if ($image.PixelWidth -ne 528 -or $image.PixelHeight -ne 441) {
            throw "Expected a 528 x 441 capture in $path"
        }
        $bounds = [Rect]::new($x, 222, 528, 441)
        $shadow = [SolidColorBrush]::new([Color]::FromArgb(1, 37, 27, 96))
        for ($i = 1; $i -le 22; $i++) {
            $layer = $bounds
            $layer.Inflate($i, $i)
            $layer.Offset(0, 10)
            $dc.DrawRoundedRectangle($shadow, $null, $layer, 12 + $i, 12 + $i)
        }
        $dc.PushClip([RectangleGeometry]::new($bounds, 12, 12))
        $dc.DrawImage($image, $bounds)
        $dc.Pop()
        $x += 576
    }
    $dc.Close()
    $bitmap = [RenderTargetBitmap]::new(1366, 768, 96, 96, [PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [PngBitmapEncoder]::new()
    $encoder.Frames.Add([BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create("$PSScriptRoot\Screenshots\$Name.png")
    try { $encoder.Save($stream) } finally { $stream.Dispose() }
}

Write-StoreScreenshot '01-Changes' 'See what changed in your book' `
    'Compare broken lines and Japanese readings with the cleaned copy.' english-light furigana-dark
Write-StoreScreenshot '02-Results' 'Find your cleaned copies' `
    'Open the folder for one book or check the results of a whole batch.' done batch
Write-StoreScreenshot '03-Retry' 'Keep your originals' `
    'Skip unnecessary copies. Restore a missing file and retry just that book.' unchanged failed
Write-StoreScreenshot '04-Themes' 'Clean up ebooks offline' `
    'Choose a light or dark window. Your books stay on your computer.' home dark
