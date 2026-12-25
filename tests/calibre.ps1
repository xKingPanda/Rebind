. "$PSScriptRoot\check.ps1"
Copy-Item "$PSScriptRoot\..\Rebind.exe" $dir
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/r:$dir\Rebind.exe" "/out:$dir\Framework.exe" "$PSScriptRoot\Framework.cs"
if ($LASTEXITCODE) { throw "Test compile failed" }
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$cleaned = & "$dir\Framework.exe" "$path"
if ($LASTEXITCODE) { throw "Framework check failed" }
foreach ($ext in 'azw3','mobi') {
 ebook-convert $cleaned "$dir\test.$ext" | Select-Object -Last 1
 if ($LASTEXITCODE) { throw "Calibre failed" }
 $source = "$dir\test.$ext"
 $hash = (Get-FileHash $source).Hash
 $earlier = "$dir\test (cleaned).epub"
 if (!(Test-Path $earlier)) { [IO.File]::WriteAllText($earlier, 'earlier copy') }
 $watch = [IO.FileSystemWatcher]::new($dir, 'Rebind-*.epub')
 $eventName = "Rebind-convert-$([guid]::NewGuid())"
 Register-ObjectEvent $watch Created -SourceIdentifier $eventName | Out-Null
 try {
  $back=[Book]::Clean($source)
  $created = Wait-Event -SourceIdentifier $eventName -Timeout 5
  if (!$created -or (Test-Path -LiteralPath $created.SourceEventArgs.FullPath)) { throw 'Missing or retained portable intermediate EPUB' }
 } finally {
  Unregister-Event -SourceIdentifier $eventName
  Remove-Event -SourceIdentifier $eventName -ErrorAction SilentlyContinue
  $watch.Dispose()
 }
 if ($hash -ne (Get-FileHash $source).Hash -or [IO.File]::ReadAllText($earlier) -ne 'earlier copy') { throw 'Conversion overwrote an existing file' }
 if ($ext -eq 'azw3' -and (Read-Page $back.Output text/part0000.html) -notmatch '<ruby>東京<rt[^>]*>とうきょう</rt>') {throw 'Lost ruby'}
 "PASS $ext"
}
$bad = "$dir\invalid.azw3"
[IO.File]::WriteAllText($bad, 'not a book')
try { [Book]::Clean($bad); throw 'Invalid Kindle file accepted' }
catch [IO.InvalidDataException] { }
if ((Get-ChildItem $dir -Filter 'Rebind-*.epub') -or (Get-ChildItem $dir -Filter '.rebind-*.tmp')) { throw 'Temporary file left after conversion' }
'PASS portable conversion cleanup'
