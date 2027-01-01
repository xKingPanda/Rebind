$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.IO.Compression,PresentationFramework,PresentationCore,WindowsBase
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot\..\Rebind.exe"))
$dir = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("Rebind-"+[guid]::NewGuid()))).FullName
$path="$dir\試験.epub"
$zip=[IO.Compression.ZipArchive]::new([IO.File]::Create($path),1)
function Add-Page($name,$data) {
 $stream=$zip.CreateEntry($name,2).Open()
 $bytes=[Text.Encoding]::UTF8.GetBytes($data)
 $stream.Write($bytes,0,$bytes.Length)
 $stream.Dispose()
}
Add-Page mimetype 'application/epub+zip'
Add-Page META-INF/container.xml '<container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container"><rootfiles><rootfile full-path="content.opf" media-type="application/oebps-package+xml"/></rootfiles></container>'
Add-Page content.opf '<package xmlns="http://www.idpf.org/2007/opf" version="3.0" unique-identifier="id"><metadata xmlns:dc="http://purl.org/dc/elements/1.1/"><dc:identifier id="id">urn:test:123</dc:identifier><dc:title>試験</dc:title><dc:language>ja</dc:language><meta property="dcterms:modified">2026-01-01T00:00:00Z</meta></metadata><manifest><item id="picture" href="pixel.png" media-type="image/png"/><item id="a" href="a.xhtml" media-type="application/xhtml+xml"/><item id="b" href="b.xhtml" properties="nav" media-type="application/xhtml+xml"/><item id="c" href="c.css" media-type="text/css"/></manifest><spine page-progression-direction="rtl"><itemref idref="a"/></spine></package>'
Add-Page b.xhtml '<html xmlns="http://www.w3.org/1999/xhtml" xmlns:epub="http://www.idpf.org/2007/ops"><head><title>Index</title></head><body><nav epub:type="toc"><ol><li><a href="a.xhtml">One</a></li></ol></nav></body></html>'
Add-Page c.css 'body{writing-mode:vertical-rl} rt {display:inline;color:blue;} ruby{ruby-position:under;}'
$imageBytes=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=')
$imageStream=$zip.CreateEntry('pixel.png').Open()
$imageStream.Write($imageBytes,0,$imageBytes.Length)
$imageStream.Dispose()
Add-Page a.xhtml '<!DOCTYPE html><html xmlns="http://www.w3.org/1999/xhtml" lang="ja"><head><title>One</title><link rel="stylesheet" href="c.css"/></head><body><section xml:lang="en"><p>She   opened the door ,<br/>  then  stepped inside .</p><p>First line.<br/>Second line.</p><p class="verse">one line<br/>another  line</p><address>One  Road<br/>north side</address><p>Keep&#160;these <em>two   words</em> together.</p><p lang="fr">Bonjour !</p><p>He was well-<br/>known.</p><p>Version  2.1 and 3.14.</p></section><p><img src="pixel.png" alt="山《やま》"/></p><div class="poem"><p>春の空<br/>あおい空</p></div><p>町を歩く<br/>。次の行</p><p>　｜東京《とうきょう》 で 本 を 読む。漢字（かんじ）。漢字《かんじ》</p><p><span class="ruby">空<span class="rt">そら</span></span>。<br/><br/><br/>A B</p><pre>水 火</pre><p>高 山《やま》</p><p>彼<a></a>私<a></a>わたし<a></a>は<a></a>宿<a></a>しゅく<a></a>題<a></a>だい<a></a>をする。</p><p>読ん<br/>だ。<a id="safe"></a></p><p>著者 山田<br/>発行所 東京</p><p>秘密（のようなもの）</p><p>星 の 海</p><p>春の風 花の色 空の青</p></body></html>'
$zip.Dispose()
$hash=(Get-FileHash $path).Hash
$r=[Book]::Clean($path)
$r
function Read-Page($file,$name) {
 $archive=[IO.Compression.ZipArchive]::new([IO.File]::OpenRead($file),0)
 try { $reader=[IO.StreamReader]::new($archive.GetEntry($name).Open());$reader.ReadToEnd();$reader.Dispose() } finally { $archive.Dispose() }
}
$html=Read-Page $r.Output a.xhtml
$archive=[IO.Compression.ZipFile]::OpenRead($r.Output)
try {
 $stream=$archive.GetEntry("pixel.png").Open()
 $buffer=[IO.MemoryStream]::new()
 $stream.CopyTo($buffer)
 $stream.Dispose()
 if([Convert]::ToBase64String($buffer.ToArray()) -cne [Convert]::ToBase64String($imageBytes) -or !$html.Contains('alt="山《やま》"')){throw "Image changed"}
} finally { $archive.Dispose() }
foreach ($expected in 'She opened the door, then stepped inside.', 'First line.<br />Second line.', 'one line<br />another  line', 'One  Road<br />north side', 'Bonjour !', 'He was well-known.', 'Version 2.1 and 3.14.', "Keep`u{a0}these <em>two words</em> together.") {
 if (!$html.Contains($expected)) { throw "English prose check failed for $expected" }
}
if (!$html.Contains('春の空<br />あおい空') -or !$html.Contains('町を歩く。次の行')) {throw 'Line break handling'}
if ($html -notlike '*高<ruby>山<rt>やま</rt></ruby>*' -or $html -notlike '*　<ruby>東京<rt>とうきょう</rt></ruby>で本を読む。漢字（かんじ）。<ruby>漢字<rt>かんじ</rt></ruby>*' -or $html -notlike '*<pre>水 火</pre>*' -or $html -notlike '*A B*' -or $html -notlike '*<rt class="rt">そら</rt>*' -or $html -like '*<br /><br /><br />*') {throw "Markup"}
if ($html -notlike '*<ruby>私<rt>わたし</rt></ruby>は<ruby>宿<rt>しゅく</rt></ruby><ruby>題<rt>だい</rt></ruby>をする。*' -or $html -notlike '*読んだ。<a id="safe"*') {throw "Inline readings"}
if ($html -notlike '*著者 山田<br />発行所 東京*' -or $html -notlike '*秘密（のようなもの）*' -or $html -notlike '*星 の 海*' -or $html -notlike '*春の風 花の色 空の青*') {throw "Intentional layout or notes changed"}
if ((Read-Page $r.Output c.css) -ne 'body{writing-mode:vertical-rl} rt {color:blue;} ruby{}' -or [io.file]::ReadAllBytes($r.Output)[8] -ne 0) {throw "Packaging"}
if ([Book]::Clean($r.Output).Output) {throw "Repeat"}
$second=[Book]::Clean($path)
if ($second.Output -eq $r.Output -or (Read-Page $second.Output a.xhtml) -notlike '*漢字（かんじ）。<ruby>漢字<rt>かんじ</rt></ruby>*' -or $hash -ne (Get-FileHash $path).Hash) {throw "Safety"}
$anchors="$dir\anchors.epub"
$zip=[IO.Compression.ZipFile]::Open($anchors,'Create')
try {
 Add-Page META-INF/container.xml '<container><rootfile full-path="book.opf"/></container>'
 Add-Page book.opf '<package/>'
 Add-Page multiline.xhtml "<html><body><p><a`n/>森<a`n/>もり<a`n/></p></body></html>"
} finally { $zip.Dispose() }
$restored=[Book]::Clean($anchors)
if (!$restored.Output -or !(Read-Page $restored.Output multiline.xhtml).Contains('<ruby>森<rt>もり</rt></ruby>')) {throw 'Multiline anchors'}
function Test-ReadingNotes($name,$notes,[switch]$WithReadings) {
 $book="$dir\$name.epub"
 $zip=[IO.Compression.ZipFile]::Open($book,'Create')
 try {
  Add-Page META-INF/container.xml '<container><rootfile full-path="book.opf"/></container>'
  Add-Page book.opf '<package/>'
  $extra=if ($WithReadings) {'｜海《うみ》と山《やま》。<ruby>空<rt>そら</rt></ruby>'}
  Add-Page chapter.xhtml "<html lang=""ja""><body><p>$notes$extra</p></body></html>"
 } finally { $zip.Dispose() }
 $before=(Get-FileHash $book).Hash
 $result=[Book]::Clean($book)
 if ((Get-FileHash $book).Hash -ne $before) {throw "Original changed in $name"}
 if (!$WithReadings) {
  if ($result.Output -or $result.Readings) {throw "Unexpected repair in $name. Reading count $($result.Readings)"}
  return
 }
 $expected="$notes<ruby>海<rt>うみ</rt></ruby>と<ruby>山<rt>やま</rt></ruby>。<ruby>空<rt>そら</rt></ruby>"
 if ($result.Readings -ne 2 -or !(Read-Page $result.Output chapter.xhtml).Contains($expected)) {throw "Changed notes or incorrect ruby in $name"}
 if ([Book]::Clean($result.Output).Output) {throw "Unexpected second pass in $name"}
}
Test-ReadingNotes single '予定（たぶん）'
Test-ReadingNotes ascii '明日(もしも)'
$notes='予定（たぶん）、雨(ときどき)、秘密（のようなもの）、彼（です）、駅（バス）、本（など）。'
Test-ReadingNotes frequent $notes
Test-ReadingNotes mixed $notes -WithReadings
'PASS Japanese notes and explicit furigana'
$example='<a/>車<a/>くるま<a/>'
$gloss='<a/>せりふ<a/>セリフ<a/>'
Test-ReadingNotes hidden ("<!--"+($example*10)+"--><code>"+($example*10)+"</code>東京<a/>です<a/>。"+$gloss)
Test-ReadingNotes incomplete ('東京<a/>です<a/>。'*3)
Test-ReadingNotes separated '<a/>私<a/> は<a/>歩く。<a/>学校 <a/> へ <a/>行った。'
Test-ReadingNotes trailing "<a/>学校<a/>へ`n<a/>行った。"
$adjacentReadings="$dir\shared-anchor.epub"
$zip=[IO.Compression.ZipFile]::Open($adjacentReadings,'Create')
try {
 Add-Page META-INF/container.xml '<container><rootfile full-path="book.opf"/></container>'
 Add-Page book.opf '<package/>'
 Add-Page chapter.xhtml '<html><body><p><a/>雨<a/>あめ<a/>空<a/>そら<a/></p></body></html>'
} finally { $zip.Dispose() }
$pair=[Book]::Clean($adjacentReadings)
if ($pair.Readings -ne 2 -or !(Read-Page $pair.Output chapter.xhtml).Contains('<p><ruby>雨<rt>あめ</rt></ruby><ruby>空<rt>そら</rt></ruby></p>')) {throw 'Shared boundary between readings'}
if ([Book]::Clean($pair.Output).Output) {throw 'Repeated shared anchor repair'}
$indexed="$dir\indexed.epub"
$zip=[IO.Compression.ZipFile]::Open($indexed,'Create')
$unmarked='<h2>金かね？</h2><strong>車くるまで</strong><b>車（たぶん）</b>'
$ordinary='<p>東京<a/>です</p><p>私<a/>は</p><p>東京<a/>です<a/>。</p><p><a/>私<a/>は</p>'
$ordinary+='<p><a/>海<a><!-- Preserve --></a>うみ<a/></p><p><a/>雨<a/>あめ<a><![CDATA[ ]]></a></p><p><a/>山<a><?keep note?></a>やま<a/></p><p><a/>空<a> </a>そら<a/></p>'
$ordinary+='<p><a id="top"/>駅<a/>です<a/></p><p><a> </a>朝<a/>です<a/></p>'
try {
 Add-Page META-INF/container.xml '<container><rootfile full-path="book.opf"/></container>'
 Add-Page book.opf '<package/>'
 Add-Page index.xhtml ('<html><body><p>'+($example*10)+$gloss+'</p><p>'+($example*9)+$gloss+'</p></body></html>')
 Add-Page story.xhtml "<html><body>$unmarked</body></html>"
 Add-Page ordinary.xhtml "<html><body>$ordinary<p>$gloss</p></body></html>"
} finally { $zip.Dispose() }
$repaired=[Book]::Clean($indexed)
if (!(Read-Page $repaired.Output story.xhtml).Contains($unmarked)) {throw 'Unmarked Japanese prose changed after unrelated anchors'}
if (!(Read-Page $repaired.Output ordinary.xhtml).Contains($ordinary)) {throw 'Incomplete markers or anchor contents changed'}
$indexPage=Read-Page $repaired.Output index.xhtml
if ($repaired.Readings -ne 20 -or !$indexPage.Contains('<ruby>車<rt>くるま</rt></ruby><ruby>せりふ<rt>セリフ</rt></ruby>') -or !$indexPage.Contains('<a />せりふ<a />セリフ<a />')) {throw 'Expected a kana gloss only beside ten complete readings'}
if ([Book]::Clean($repaired.Output).Output) {throw 'Repeated anchor repairs'}
'PASS unrelated anchors leave plain prose intact'
"PASS $dir"
