$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot\..\Rebind.exe"))
$dir=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("Rebind-negative-"+[guid]::NewGuid()))
try {
 foreach ($ext in 'azw','AZW3','mobi') {
    $file="$dir\unsupported.$ext"
    [IO.File]::WriteAllText($file,'original')
    $original=(Get-FileHash $file).Hash
    try { [void][Book]::Clean($file); throw "Accepted $ext" }
    catch [IO.InvalidDataException] { if ($_.Exception.Message -notlike '*Unsupported format*') {throw} }
    if ((Get-FileHash $file).Hash -ne $original -or @(Get-ChildItem $dir -Force).Count -ne 1) {throw "Modified $ext"}
    Remove-Item -LiteralPath $file
    "PASS unsupported $ext"
 }
 foreach ($case in 'broken','incomplete','duplicate','signed','encrypted','invalid-xml','deep','bad-package','wrong-package','bad-container','unknown-encryption') {
    $file="$dir\$case.epub"
    if ($case -eq 'broken') { [IO.File]::WriteAllText($file,'invalid') }
    else {
        $archive=[IO.Compression.ZipFile]::Open($file,'Create')
        function Add-Part($name,$value) {
            $writer=[IO.StreamWriter]::new($archive.CreateEntry($name).Open())
            $writer.Write($value)
            $writer.Dispose()
        }
        try {
            if ($case -eq 'bad-container') { Add-Part 'META-INF/container.xml' '<container>' }
            else { Add-Part 'META-INF/container.xml' '<container><rootfile full-path="book.opf"/></container>' }
            if ($case -eq 'bad-package') { Add-Part 'book.opf' '<package>' }
            elseif ($case -eq 'wrong-package') { Add-Part 'book.opf' '<html/>' }
            elseif ($case -ne 'incomplete') { Add-Part 'book.opf' '<package/>' }
            if ($case -eq 'duplicate') { Add-Part 'book.opf' '<package/>' }
            if ($case -eq 'signed') { Add-Part 'META-INF/signatures.xml' '<signatures/>' }
            if ($case -eq 'encrypted') { Add-Part 'META-INF/encryption.xml' '<encryption><EncryptionMethod Algorithm="encrypted"/></encryption>' }
            if ($case -eq 'unknown-encryption') { Add-Part 'META-INF/encryption.xml' '<encryption><EncryptedData/></encryption>' }
            $text='東京《とうきょう》'
            if ($case -eq 'invalid-xml') { $text='<p>' }
            if ($case -eq 'deep') { $text=('<div>'*300)+$text+('</div>'*300) }
            Add-Part 'chapter.xhtml' "<html><body>$text</body></html>"
        } finally { $archive.Dispose() }
    }
    $original=(Get-FileHash $file).Hash
    $rejected=$false
    try { [void][Book]::Clean($file) } catch [IO.InvalidDataException] {
        if ($case -eq 'broken' -and $_.Exception.Message -notlike '*This EPUB is damaged. Try a fresh copy.*') { throw }
        $rejected=$true
    }
    if (!$rejected -or $original -ne (Get-FileHash $file).Hash -or @(Get-ChildItem $dir -Force).Count -ne 1) {throw "Unsafe result for $case"}
    Remove-Item -LiteralPath $file
    "PASS $case"
 }
} finally {
 if ($dir.Parent.FullName -eq [io.path]::GetFullPath($env:TEMP).TrimEnd('\') -and $dir.Name -match '^Rebind-negative-[0-9a-f-]+$') {
  Remove-Item -LiteralPath $dir.FullName -Recurse -Force
 }
}
