. "$PSScriptRoot\check.ps1"
Copy-Item "$PSScriptRoot\..\Rebind.exe" $dir
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/r:$dir\Rebind.exe" "/out:$dir\Framework.exe" "$PSScriptRoot\Framework.cs"
if ($LASTEXITCODE) { throw "Test compile failed" }
$cleaned = & "$dir\Framework.exe" "$path"
if ($LASTEXITCODE) { throw "Framework check failed" }
foreach ($ext in 'azw3','mobi') {
 ebook-convert $cleaned "$dir\test.$ext" | Select-Object -Last 1
 if ($LASTEXITCODE) { throw "Calibre failed" }
 $back=[Book]::Clean("$dir\test.$ext")
 if ($ext -eq 'azw3' -and (Read-Page $back.Output text/part0000.html) -notmatch '<ruby>東京<rt[^>]*>とうきょう</rt>') {throw 'Lost ruby'}
 "PASS $ext"
}
