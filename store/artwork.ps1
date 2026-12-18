using namespace System.Windows
using namespace System.Windows.Media
using namespace System.Windows.Media.Imaging
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
function Gradient($a,$b,$angle=90) {
    [LinearGradientBrush]::new([Color]$a,[Color]$b,[double]$angle)
}
function Shape($ink,$data) {
    $dc.DrawGeometry([Brush]$ink,$null,[Geometry]::Parse($data))
}
function Write-Art($name,$width,$height,$scale,$center,$titleY) {
    $visual=[DrawingVisual]::new()
    $dc=$visual.RenderOpen()
    $dc.DrawRectangle((Gradient '#26205F' '#7461ED' 56),$null,[Rect]::new(0,0,$width,$height))
    $dc.PushTransform([ScaleTransform]::new(($width/1920),($height/1080)))
    $halo=[RadialGradientBrush]::new([Color]'#836BFF',[Color]'#00735AF6')
    $dc.DrawEllipse($halo,$null,[Point]::new(960,425),930,715)
    if($titleY){$dc.PushTransform([TranslateTransform]::new(0,120))}
    foreach($side in 1,-1) {
        $dc.PushTransform([ScaleTransform]::new($side,1,960,0))
        for($i=0;$i -lt 9;$i++){
            $dc.PushTransform([TranslateTransform]::new(0,($i*36)))
            Shape (Gradient '#998FEEFF' '#00594ACA' 10) 'M-50,290 C370,910 650,430 1030,945 L1030,1300 H-50 Z'
            Shape '#5596CFFF' 'M-50,290 C370,910 650,430 1030,945 C650,435 370,915 -50,295 Z'
            $dc.Pop()
        }
        $dc.Pop()
    }
    if($titleY){$dc.Pop()}
    $dc.Pop()
    $dc.PushTransform([TranslateTransform]::new(($width/2),$center))
    $dc.PushTransform([ScaleTransform]::new($scale,$scale))
    foreach($star in @(@(-397,-123,17),@(356,-199,29),@(420,-113,10),@(-303,-216,9),@(-478,25,7),@(501,58,6))) {
        $dc.PushTransform([TranslateTransform]::new($star[0],$star[1]))
        $dc.PushTransform([ScaleTransform]::new($star[2],$star[2]))
        Shape '#D8F5FF' 'M0,-1 Q0,0 1,0 Q0,0 0,1 Q0,0 -1,0 Q0,0 0,-1Z'
        $dc.Pop(); $dc.Pop()
    }
    for($i=3;$i -ge 1;$i--){
        $dc.PushTransform([ScaleTransform]::new((1+$i*.045),1))
        $dc.PushTransform([TranslateTransform]::new(0,($i*15)))
        Shape (Gradient '#999BEAFF' '#5442CE' 65) 'M-270,-143 Q-120,-157 0,-44 Q120,-157 270,-143 L270,145 Q115,130 0,226 Q-115,130 -270,145 Z'
        $dc.Pop();$dc.Pop()
    }
    Shape (Gradient '#FFFFFF' '#C5C9FF' 25) 'M-270,-178 Q-137,-199 -12,-88 L-12,207 Q-130,100 -270,114 Z'
    Shape (Gradient '#EDF5FF' '#9789FF' 144) 'M12,-88 Q137,-199 270,-178 L270,114 Q130,100 12,207 Z'
    Shape (Gradient '#8572E7' '#C3C8FF' 15) 'M12,-88 L166,-228 L166,79 L12,207 Z'
    Shape (Gradient '#FFFFFF' '#DFF9FF' 40) 'M12,-97 Q70,-178 133,-246 L133,61 Q78,107 12,189 Z'
    if($titleY){
        $shade=[RadialGradientBrush]::new([Color]'#AC271971',[Color]'#00271971')
        $dc.DrawEllipse($shade,$null,[Point]::new(0,410),544,200)
        $title=[FormattedText]::new('Rebind',[cultureinfo]'en-US',[FlowDirection]::LeftToRight,[Typeface]::new('Segoe UI Bold'),166,[Brushes]::White,1.0)
        $dc.DrawText($title,[Point]::new((-$title.Width/2),$titleY))
    }
    $dc.Pop();$dc.Pop();$dc.Close()
    foreach($factor in 1,0.25) {
        $render=[RenderTargetBitmap]::new(($width*$factor),($height*$factor),(96*$factor),(96*$factor),[PixelFormats]::Pbgra32)
        $render.Render($visual)
        $encoder=[PngBitmapEncoder]::new()
        $encoder.Frames.Add([BitmapFrame]::Create($render))
        $file=if($factor -eq 1){"$PSScriptRoot\..\bin\Submission-1.3.0\$name.png"}else{"$PSScriptRoot\..\bin\$name-preview.png"}
        $stream=[IO.File]::Create($file)
        try { $encoder.Save($stream) } finally { $stream.Dispose() }
    }
}
Write-Art Hero 1920 1080 1.12 417 0
Write-Art Poster 1440 2160 1.45 630 310
Write-Art Box 2160 2160 1.58 568 300
