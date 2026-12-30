#requires -Version 7.4
param(
    [Parameter(Mandatory)][string]$Directory,
    [switch]$Record,
    [string]$Commit = $env:GITHUB_SHA,
    [string]$RunId = $env:GITHUB_RUN_ID,
    [string]$RecordSha256 = $env:REBIND_RECORD_SHA256
)

$ErrorActionPreference = 'Stop'
$Directory = (Resolve-Path -LiteralPath $Directory).Path
$path = Join-Path $Directory 'Rebind.json'
if (!$Record -and ($RecordSha256 -notmatch '^[a-f0-9]{64}$' -or
    (Get-FileHash -LiteralPath $path).Hash -ne $RecordSha256)) {
    throw 'Release record digest does not match the build job.'
}
$exe = Join-Path $Directory 'Rebind.exe'
$version = [version](Get-Item -LiteralPath $exe).VersionInfo.FileVersion
if ($version -le [version]'1.4.0.0') { throw "Retired version $version. Build a newer candidate." }
if ($version.Revision -ne 0) { throw 'Expected a zero revision for the Store.' }
$file = "Rebind-$version-x64-Store.msix"
$package = Join-Path $Directory $file
$hash = (Get-FileHash -LiteralPath $exe).Hash.ToLowerInvariant()
$checksum = "$hash  Rebind.exe" + [char]10
$archive = [IO.Compression.ZipFile]::OpenRead($package)
try {
    $reader = [IO.StreamReader]::new($archive.GetEntry('AppxManifest.xml').Open())
    try { $identity = ([xml]$reader.ReadToEnd()).Package.Identity } finally { $reader.Dispose() }
    $expected = ([xml](Get-Content -Raw -LiteralPath "$PSScriptRoot/AppxManifest.xml")).Package.Identity
    if ($identity.Name -cne $expected.Name -or $identity.Publisher -cne $expected.Publisher -or
        $identity.ProcessorArchitecture -cne 'x64' -or $identity.Version -cne $version.ToString()) {
        throw 'MSIX identity does not match the Store product and executable.'
    }
    $embedded = $archive.GetEntry('Rebind.exe').Open()
    try {
        if ((Get-FileHash -InputStream $embedded).Hash -ne $hash) { throw 'Packaged and portable executables differ.' }
    } finally { $embedded.Dispose() }
} finally { $archive.Dispose() }

$candidate = [ordered]@{
    commit = $Commit
    run = $RunId
    product = $identity.Name
    publisher = $identity.Publisher
    version = $version.ToString()
    package = $file
    packageSha256 = (Get-FileHash -LiteralPath $package).Hash.ToLowerInvariant()
    exeSha256 = $hash
}
if ($Record) {
    [IO.File]::WriteAllText("$exe.sha256", $checksum)
    $candidate | ConvertTo-Json | Set-Content -LiteralPath $path
} else {
    if ($Commit -cnotmatch '^[0-9a-f]{40}$' -or $RunId -notmatch '^[1-9][0-9]*$') {
        throw 'A GitHub commit and workflow run are required for release.'
    }
    if ([IO.File]::ReadAllText("$exe.sha256") -cne $checksum) { throw 'Incorrect portable checksum.' }
    $saved = Get-Content -Raw -LiteralPath $path | ConvertFrom-Json -AsHashtable
    foreach ($key in $candidate.Keys) {
        if ($saved[$key] -isnot [string] -or $saved[$key] -cne $candidate[$key]) {
            throw "Release record mismatch for $key."
        }
    }
}
return $candidate
