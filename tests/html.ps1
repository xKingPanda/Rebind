function Test-Html {
 $page=@'
<!DOCTYPE html>
<html><head><meta charset="utf-8"><title>My  title</title></head>
<body><script>if (n < 1) s = "<p>keep  script</p>";</script>
<!-- <p>keep  comment</p> --><img alt="a > b" src="cover.jpg">
<p id="a">The  train<br>arrived . <em>Very  late</em> &amp; cold.</p>
<p lang="ja">本 を 読 む 。</p><p lang="fr">Bonjour !</p>
<pre><code>Leave  this</code></pre><div class="poem"><p>Keep  verse</p></div>
<p style="white-space:pre">No  change</p><p>Use <code>two  spaces</code></p>
</body></html>
'@
 foreach ($ext in 'html','HTM','xhtml') {
  $book="$dir\ページ.$ext"
  $raw=$page
  if ($ext -eq 'xhtml') {
   $raw=$page.Replace('<html>','<html xmlns="http://www.w3.org/1999/xhtml">').Replace('<br>','<br/>').Replace('utf-8">','utf-8"/>').Replace('jpg">','jpg"/>').Replace('<script>','<script><![CDATA[').Replace('</script>',']]></script>')
  }
  $encoding=[Text.UTF8Encoding]::new($ext -ne 'HTM')
  [IO.File]::WriteAllText($book,$raw,$encoding)
  $before=(Get-FileHash $book).Hash
  $prior="$dir\ページ (cleaned).$ext"
  [IO.File]::WriteAllText($prior,'Earlier copy')
  Test-Drop $book "Your $($ext.ToUpperInvariant()) is ready"
  $saved="$dir\ページ (cleaned) 2.$ext"
  if ($root.FindName('Reveal').Tag -cne $saved) {throw 'Wrong HTML destination'}
  $expected=$raw.Replace('The  train<br>arrived .','The train arrived.').Replace('The  train<br/>arrived .','The train arrived.').Replace('Very  late','Very late').Replace('本 を 読 む 。','本を読む。')
  $bytes=[byte[]]($encoding.GetPreamble()+$encoding.GetBytes($expected))
  if ([Convert]::ToBase64String([IO.File]::ReadAllBytes($saved)) -cne [Convert]::ToBase64String($bytes)) {throw "Unexpected $ext content"}
  Test-Drop $saved 'No changes found'
  if ((Get-FileHash $book).Hash -ne $before -or [IO.File]::ReadAllText($prior) -cne 'Earlier copy') {throw 'HTML overwrite'}
 }
 $bad="$dir\broken.html"
 foreach ($invalid in ('<html><meta charset=shift_jis><body><p>Not  UTF8</p></body></html>'),'<p>Not  a book</p>','<html><body><p>Oops  here</body></html>','<html><body><script><p>Keep  script</p></body></html>') {
  [IO.File]::WriteAllText($bad,$invalid)
  try { [Book]::Clean($bad); throw 'Accepted broken HTML' }
  catch [IO.InvalidDataException] { if ($_.Exception.Message -notlike '*HTML*') {throw} }
 }
 Test-Drop @($bad,$r.Output,$book) 'Finished 3 books'
 if ($root.FindName('Detail').Text -ne '1 saved  ·  1 unchanged  ·  1 failed' -or
     $root.FindName('Results').Items[2].Output -cne "$dir\ページ (cleaned) 3.xhtml") {throw 'Mixed HTML batch'}
 if (Get-ChildItem $dir -Filter .rebind-*.tmp -Force) {throw 'HTML staging file'}
 'PASS HTML, HTM, XHTML spacing, line breaks, markup, originals, repeated cleanup and errors'
}
Test-Html
