#requires -Version 7.4
param(
    [switch]$Store,
    [string]$OutputDirectory,
    [string]$MakeAppx = "$PSScriptRoot\..\bin\sdk\bin\10.0.26100.0\x64\makeappx.exe"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
if ($Store -and $env:GITHUB_ACTIONS -eq 'true') {
    $commit = git -C $root rev-parse HEAD
    if ($LASTEXITCODE -or $commit -cne $env:GITHUB_SHA) { throw 'Checkout does not match the workflow commit.' }
    $changes = git -C $root status --porcelain -- src store
    if ($LASTEXITCODE -or $changes) { throw 'Source or packaging files changed before the build.' }
}
$MakeAppx = (Resolve-Path -LiteralPath $MakeAppx).Path
$manifest = [xml](Get-Content -Raw "$PSScriptRoot\AppxManifest.xml")
$identity = $manifest.Package.Identity
$label = 'Store'
if (!$Store) {
    $identity.Name = 'Rebind.LocalTest'
    $identity.Publisher = 'CN=Rebind Local Test'
    $manifest.Package.Properties.PublisherDisplayName = 'Local Test'
    $label = 'PREVIEW-DO-NOT-UPLOAD'
}
$work = (New-Item -ItemType Directory -Path "$root\bin\store\$([guid]::NewGuid())").FullName
$payload = (New-Item -ItemType Directory -Path "$work\payload").FullName
Copy-Item "$root\src" $work -Recurse
& "$work\src\build.cmd"
if ($LASTEXITCODE) { throw 'Rebind compilation failed.' }
$version = [version](Get-Item "$work\Rebind.exe").VersionInfo.FileVersion
if ([Reflection.AssemblyName]::GetAssemblyName("$work\Rebind.exe").Version -ne $version) {
    throw 'The assembly and file versions must match.'
}
if ($version.Revision -ne 0) { throw 'The Store reserves the fourth version number. Set it to zero.' }
$identity.Version = $version.ToString()
$manifest.Save("$payload\AppxManifest.xml")
Copy-Item "$work\Rebind.exe" $payload
New-Item -ItemType Directory "$payload\Assets" | Out-Null
foreach ($logo in 'Square44x44Logo','Square150x150Logo','StoreLogo') {
    Copy-Item "$PSScriptRoot\Assets\$logo.png" "$payload\Assets"
}

$package = "$work\candidate.msix"
& $MakeAppx pack /d $payload /p $package /h SHA256
if ($LASTEXITCODE) { throw 'MSIX packaging failed.' }
& $MakeAppx unpack /p $package /d "$work\unpacked"
if ($LASTEXITCODE) { throw 'MSIX extraction failed.' }
foreach ($file in Get-ChildItem $payload -Recurse -File) {
    $relative = [IO.Path]::GetRelativePath($payload, $file.FullName)
    if ((Get-FileHash $file.FullName).Hash -ne (Get-FileHash "$work\unpacked\$relative").Hash) {
        throw "Package content mismatch for $relative"
    }
}
Copy-Item "$root\tests" "$work\unpacked" -Recurse
Copy-Item "$PSScriptRoot\Sample.epub" "$work\unpacked\tests"
foreach ($test in 'window','rejections','portable') {
    & "$PSHOME\pwsh.exe" -NoProfile -STA -File "$work\unpacked\tests\$test.ps1"
    if ($LASTEXITCODE) { throw "$test failed on the packaged executable." }
}
$verified = "$work\Rebind-$version-x64-$label.msix"
Move-Item -LiteralPath $package -Destination $verified

if ($Store -and $env:GITHUB_ACTIONS -eq 'true' -and $env:RUNNER_ENVIRONMENT -eq 'github-hosted') {
    $hashBefore = (Get-FileHash $verified).Hash
    & powershell.exe -NoProfile -STA -File "$root\tests\installed.ps1" -Package $verified -SignTool (Join-Path (Split-Path $MakeAppx) 'signtool.exe')
    if ($LASTEXITCODE -or (Get-FileHash $verified).Hash -ne $hashBefore) { throw 'Installed package check failed.' }
}

if ($Store -and !$OutputDirectory) { $OutputDirectory = "$work/dist" }
if ($OutputDirectory) {
    $tag = 'v' + $version.ToString(3)
    if ($env:RELEASE_TAG) {
        $pattern = '^' + [regex]::Escape($tag)
        if ($env:PRERELEASE -eq 'true') { $pattern += '-(alpha|beta|rc)\.[1-9][0-9]*' }
        if ($env:RELEASE_TAG -cnotmatch ($pattern + '$')) {
            throw "Release tag or channel does not match $tag."
        }
    }
    $OutputDirectory = (New-Item -ItemType Directory $OutputDirectory).FullName
    Copy-Item -LiteralPath $verified -Destination $OutputDirectory
    $exe = "$OutputDirectory/Rebind.exe"
    Copy-Item -LiteralPath "$work/unpacked/Rebind.exe" -Destination $exe
    if ($Store) {
        $candidate = & "$PSScriptRoot/candidate.ps1" -Directory $OutputDirectory -Record
        Write-Host ($candidate | ConvertTo-Json)
    } else {
        $hash = (Get-FileHash $exe).Hash.ToLowerInvariant()
        [IO.File]::WriteAllText("$exe.sha256", "$hash  Rebind.exe" + [char]10)
    }
    $verified = Join-Path $OutputDirectory (Split-Path $verified -Leaf)
}
Write-Host "Verified $verified"
