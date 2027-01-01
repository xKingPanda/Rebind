function Test-Lines {
 $source=@'
<p>One<br/>more<br/>word<br/>for<br/>you here.</p>
<p>To walk<br/>a<br/>little more.</p>
<p class="list">black<br/>green<br/>dark blue</p>
<p>one<br/>two<br/>three</p>
<p lang="ja">彼は駅まで歩い <br/>
 ていた。</p>
<p>One<br/>more.</p><p>One<br/>More<br/>word now.</p>
<p class="verse">One<br/>more<br/>word now.</p>
<p>One<br/>more<br class="page"/>word now.</p>
<p>前の行<br/>　あたらしい行</p><p>春の空<br/>明るい空</p>
'@
 $expected=$source.Replace('One<br/>more<br/>word<br/>for<br/>you here.', 'One more word for you here.').
     Replace('To walk<br/>a<br/>little more.', 'To walk a little more.').
     Replace('One<br/>More<br/>word now.', 'One<br/>More word now.') -replace '歩い <br/>\r?\n ていた', '歩いていた'
 $protected='<p>He said<br><span>some words</span></br>to me</p><p class="verse"/><p class="verse"/>'
 $book="$dir\lines.epub"
 $zip=[IO.Compression.ZipFile]::Open($book,'Create')
 try {
  Add-Page META-INF/container.xml '<container><rootfile full-path="book.opf"/></container>'
  Add-Page book.opf '<package/>'
  Add-Page prose.xhtml "<html><body>$source</body></html>"
  Add-Page protected.xhtml "<html><body>$protected</body></html>"
 } finally { $zip.Dispose() }
 $hash=(Get-FileHash $book).Hash
 $saved=[Book]::Clean($book).Output
 if (!(Read-Page $saved protected.xhtml).Contains($protected)) {throw 'Text inside a break or verse layout was lost'}
 $actual=[xml](Read-Page $saved prose.xhtml)
 $want=[xml]"<html><body>$expected</body></html>"
 if ($actual.OuterXml -cne $want.OuterXml) {throw "Unexpected EPUB lines $($actual.OuterXml)"}
 if ([Book]::Clean($saved).Output -or (Get-FileHash $book).Hash -ne $hash) {throw 'EPUB line repair was unstable'}
 foreach ($type in 'xhtml','html') {
  $book="$dir\lines.$type"
  $br=if ($type -eq 'html') {'<br>'} else {'<br/>'}
  [IO.File]::WriteAllText($book,"<html><body>$source</body></html>".Replace('<br/>',$br))
  $hash=(Get-FileHash $book).Hash
  $saved=[Book]::Clean($book).Output
  if ([IO.File]::ReadAllText($saved) -cne "<html><body>$expected</body></html>".Replace('<br/>',$br)) {throw "Unexpected $type lines"}
  if ([Book]::Clean($saved).Output -or (Get-FileHash $book).Hash -ne $hash) {throw "Unstable $type line repair"}
 }
 $book="$dir\nonempty.xhtml"
 [IO.File]::WriteAllText($book,'<html><body><p>He ran.<br>little words</br>because his train arrived.</p></body></html>')
 if ([Book]::Clean($book).Output) {throw 'Unexpected rewrite of nonempty XHTML break'}
 $book="$dir\emphasis.epub"
 $zip=[IO.Compression.ZipFile]::Open($book,'Create')
 try {
  Add-Page META-INF/container.xml '<container><rootfile full-path="book.opf"/></container>'
  Add-Page book.opf '<package/>'
  Add-Page prose.xhtml '<html><body><p>He <em>saw</em> the  train<br/>come in.</p></body></html>'
 } finally { $zip.Dispose() }
 Test-Drop $book 'Your EPUB is ready'
 if (!(Read-Page $root.FindName('Reveal').Tag prose.xhtml).Contains('He <em>saw</em> the train come in.')) {throw 'Inline markup changed'}
 Invoke-Button $root.FindName('Compare')
 Test-Example "He saw the  train`ncome in." 'He saw the train come in.'
 Invoke-Button $root.FindName('Back')
 'PASS line repairs, protected content, repeat cleanup and inline comparison'
}
Test-Lines
