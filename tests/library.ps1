param([Parameter(Mandatory)][string]$Folder,[switch]$Convert)
$ErrorActionPreference='Stop'
$failed=0
$books=Get-ChildItem -LiteralPath $Folder -Filter *.epub -File | Where-Object { $_.Name -notmatch '\(cleaned\)' }
if (!$books) {throw 'No original EPUBs found'}
$dir=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("Rebind-Check-"+[guid]::NewGuid()))
function Read-Data($entry){
 $reader=[io.streamreader]::new($entry.Open())
 try { $reader.ReadToEnd() } finally { $reader.Dispose() }
}
function Get-Digest($entry){
 $stream=$entry.Open()
 try { (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
}
function Get-VisibleText($xml){
 $body=[regex]::Replace($xml,'(?s)<head\b.*?</head>','')
 $body=[net.webutility]::HtmlDecode(($body -replace '<[^>]+>',''))
 $body -creplace '[\s（）()《》｜]',''
}
function Get-References($html){
 ([regex]::Matches($html,'(?:href|id|src|writing-mode|xml:lang)="[^"]+"')|ForEach-Object Value) -join '|'
}
function Get-Readings($html){
 foreach($match in [regex]::Matches($html,'(?s)<rt\b[^>]*>(.*?)</rt>')){
  [net.webutility]::HtmlDecode(($match.Groups[1].Value -replace '<[^>]*>','' -replace '\s',''))
 }
}
function Get-AllHtml($file){
 $zip=[io.compression.zipfile]::OpenRead($file)
 try { ($zip.Entries | Where-Object Name -Match '\.x?html?$' | ForEach-Object {Read-Data $_}) -join '' } finally {$zip.Dispose()}
}
try {
 Copy-Item "$PSScriptRoot\..\Rebind.exe" $dir
 & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/r:$dir\Rebind.exe" "/out:$dir\Library.exe" "$PSScriptRoot\Library.cs"
 if ($LASTEXITCODE) {throw 'Compilation failed'}
 foreach($book in $books){
  $name=$book.Name.Split(' ')[0]
  $hash=(Get-FileHash -LiteralPath $book.FullName).Hash
  $path="$dir\input.epub"
  try {
   Copy-Item -LiteralPath $book.FullName -Destination $path
   $counts=& "$dir\Library.exe" $path
   if ($LASTEXITCODE) {throw "Rebind failed"}
   $output="$dir\input (cleaned).epub"
   $changed=Test-Path -LiteralPath $output
   if (!$changed) {$output=$path}
   $before=[io.compression.zipfile]::OpenRead($path)
   $after=[io.compression.zipfile]::OpenRead($output)
   try {
    if($before.Entries.Count -ne $after.Entries.Count){throw 'Archive file count changed'}
    foreach($e in $before.Entries){
     $other=$after.GetEntry($e.FullName)
     if(!$other){throw "Missing $($e.FullName)"}
     if ($e.Name -match '\.x?html?$'){
      $a=Read-Data $e
      $b=Read-Data $other
      if ($a -ceq $b){continue}
      if ((Get-VisibleText $a) -cne (Get-VisibleText $b)){throw "Text changed in $($e.Name)"}
      if ((Get-References $a) -cne (Get-References $b)){throw "Links changed in $($e.Name)"}
      if ([regex]::IsMatch($b,'<ruby[^>]*>\s*<rt|<rt[^>]*>\s*</rt>')){throw 'Empty ruby'}
      $parsed=[xml]$b
     } elseif ((Get-Digest $e) -ne (Get-Digest $other)){throw "Resource change $($e.Name)"}
    }
   } finally {$before.Dispose();$after.Dispose()}
   $html=Get-AllHtml $output
   $rt=@(Get-Readings $html)
   $roundtrip='skipped'
   if($Convert){
    & ebook-convert $output "$dir\kindle.azw3" 2>&1 | Out-Null
    if($LASTEXITCODE){throw 'AZW3 conversion failed'}
    & ebook-convert "$dir\kindle.azw3" "$dir\returned.epub" --epub-version 3 2>&1 | Out-Null
    if($LASTEXITCODE){throw 'EPUB return failed'}
    $returned=@(Get-Readings (Get-AllHtml "$dir\returned.epub"))
    $roundtrip=$returned.Count
    if (($rt|Sort-Object -CaseSensitive) -join '|' -cne (($returned|Sort-Object -CaseSensitive) -join '|')){throw "Readings differ $($rt.Count) vs $roundtrip"}
   }
   "PASS $name $counts ruby=$($rt.Count) roundtrip=$roundtrip"
  } catch { $failed++; "FAIL $name $($_.Exception.Message)" }
  finally {
   if((Get-FileHash -LiteralPath $book.FullName).Hash -ne $hash){throw "Original changed $name"}
   Get-ChildItem -LiteralPath $dir.FullName -File | Where-Object Extension -In '.epub','.azw3' | Remove-Item
  }
 }
 if ($failed) {throw "$failed book checks failed"}
} finally {
 if ($dir.Parent.FullName -eq [io.path]::GetFullPath($env:TEMP).TrimEnd('\') -and $dir.Name -match '^Rebind-Check-[0-9a-f-]+$') {
  Remove-Item -LiteralPath $dir.FullName -Recurse -Force
 }
}
