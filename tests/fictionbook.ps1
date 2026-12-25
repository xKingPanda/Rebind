function Test-FictionBook {
 $book="$dir\読書.FB2"
 $xml=@'
<FictionBook xmlns="http://www.gribuser.ru/xml/fictionbook/2.0">
 <description><title-info><book-title>My  Book</book-title><lang>en-US</lang></title-info></description>
 <body><section>
  <p>The  train arrived . <emphasis>Very  late</emphasis> <code>two  spaces</code></p>
  <p xml:lang="ja">本 を 読 む 。東京《とうきょう》</p>
  <p xml:lang="fr">Bonjour !</p><p xml:space="preserve">Keep  this</p>
  <poem><stanza><v>Slow  train</v></stanza></poem>
 </section></body>
 <body name="notes"><section id="note"><p>Note  one</p></section></body>
 <binary id="pic" content-type="image/png">iVBORw0KGgo=</binary>
</FictionBook>
'@
 [IO.File]::WriteAllText($book,$xml,[Text.Encoding]::Unicode)
 $before=(Get-FileHash $book).Hash
 $prior="$dir\読書 (cleaned).fb2"
 [IO.File]::WriteAllText($prior,'My edits')
 Test-Drop $book 'Your FB2 is ready'
 $saved="$dir\読書 (cleaned) 2.fb2"
 if ($root.FindName('Reveal').Tag -ne $saved) {throw 'Wrong FB2 destination'}
 Save-View fb2
 $expected=$xml.Replace('The  train arrived .','The train arrived.').Replace('Very  late','Very late').Replace('本 を 読 む 。','本を読む。').Replace('Note  one','Note one')
 $actual=[Xml.Linq.XDocument]::Load($saved)
 if (![Xml.Linq.XNode]::DeepEquals($actual.Root,[Xml.Linq.XDocument]::Parse($expected).Root)) {throw 'Unexpected FB2 content'}
 Test-Drop $saved 'No changes found'
 if ((Get-FileHash $book).Hash -ne $before -or [IO.File]::ReadAllText($prior) -cne 'My edits') {throw 'FB2 overwrite'}
 $bad="$dir\damaged.fb2"
 foreach ($invalid in '<broken','<FictionBook/>',('<!DOCTYPE FictionBook>' + $xml),$xml.Replace('body','other')) {
  [IO.File]::WriteAllText($bad,$invalid)
  try { [Book]::Clean($bad); throw 'Accepted invalid FB2' }
  catch [IO.InvalidDataException] { if ($_.Exception.Message -notlike '*FB2*') {throw} }
  catch { throw }
 }
 Test-Drop @($bad,$book,$r.Output) 'Finished 3 books'
 if ($root.FindName('Detail').Text -ne '1 saved  ·  1 unchanged  ·  1 failed') {throw 'Mixed batch'}
 if (@(Get-ChildItem $dir -Filter *.fb2).Count -ne 5 -or (Get-ChildItem $dir -Filter .rebind-*.tmp -Force)) {throw 'Extra files'}
 $occupied=New-Item -ItemType Directory -Path "$dir\occupied"
 $inputBook=Join-Path $occupied 'Novel.fb2'
 Copy-Item $book $inputBook
 $existing=New-Item -ItemType Directory -Path "$occupied\Novel (cleaned).fb2"
 if ([Book]::Clean($inputBook).Output -ne "$occupied\Novel (cleaned) 2.fb2" -or
     !(Test-Path $existing.FullName -PathType Container)) {throw 'Folder collision'}
 'PASS FB2 spacing, preservation, repeat, errors and mixed batch'
}
Test-FictionBook
