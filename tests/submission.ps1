# Run with pwsh in a separate process. No network or real credentials.
$ErrorActionPreference = 'Stop'
$env:TENANT_ID = [guid]::NewGuid()
$env:CLIENT_ID = $env:CLIENT_SECRET = 'fixture'
$env:GITHUB_SHA = 'a' * 40
$env:GITHUB_RUN_ID = '100'
$env:GITHUB_REF_NAME = 'v1.4.1'
$fileVersion = '1.4.1.0'
function Get-Item { @{ VersionInfo = @{ FileVersion = $fileVersion } } }
function Compress-Archive($LiteralPath, $DestinationPath) { New-Item -ItemType File $DestinationPath | Out-Null }
function Invoke-RestMethod($Uri, $Method, $Headers, $Body, $InFile, $ContentType) {
    $calls.Add("$Method $Uri")
    switch -Wildcard ($Uri) {
        'https://login.microsoftonline.com/*' { return @{ access_token = 'fixture' } }
        '*/applications/9MZ84BWPNXCL' {
            return @{ lastPublishedApplicationSubmission = @{ id = 1 }; pendingApplicationSubmission = $pending }
        }
        '*/submissions/1' { return $fixture | ConvertFrom-Json }
        '*/submissions' { return $fixture | ConvertFrom-Json }
        '*/submissions/2' {
            $update = $Body | ConvertFrom-Json
            if ($Method -ne 'Put' -or $update.targetPublishMode -ne 'Immediate' -or
                $update.applicationPackages[0].fileStatus -ne 'PendingDelete' -or
                $update.applicationPackages[1].fileStatus -ne 'PendingUpload' -or
                $update.applicationPackages[1].fileName -ne 'Rebind-1.4.1.0-x64-Store.msix' -or
                $update.listings.example -ne 'preserved') { throw 'Incorrect submission payload' }
        }
        'https://upload.invalid/package' { if ($Headers.Authorization -or !$InFile) { throw 'Invalid blob upload' } }
        '*/commit' { return }
        '*/status' { return @{ status = $status } }
        default { throw "Unexpected request $Uri" }
    }
}
$work = [IO.Directory]::CreateTempSubdirectory('rebind-submission-').FullName
$dist = (New-Item -ItemType Directory "$work/dist").FullName
$payload = (New-Item -ItemType Directory "$work/payload").FullName
$submit = "$work/store/submit.ps1"
New-Item -ItemType Directory "$work/store" | Out-Null
foreach ($file in 'submit.ps1','candidate.ps1','AppxManifest.xml') {
    Copy-Item -LiteralPath "$PSScriptRoot/../store/$file" -Destination "$work/store"
}
$manifest = [xml](Get-Content -Raw "$work/store/AppxManifest.xml")
$manifest.Package.Identity.Version = $fileVersion
$manifest.Save("$payload/AppxManifest.xml")
Set-Content "$payload/Rebind.exe" 'fixture'
Copy-Item "$payload/Rebind.exe" $dist
$package = "$dist/Rebind-$fileVersion-x64-Store.msix"
[IO.Compression.ZipFile]::CreateFromDirectory($payload, $package)
$null = & "$work/store/candidate.ps1" -Directory $dist -Record
$env:REBIND_RECORD_SHA256 = (Get-FileHash "$dist/Rebind.json").Hash
$calls = [Collections.Generic.List[string]]::new()
$fixture = '{"id":"2","fileUploadUrl":"https://upload.invalid/package","targetPublishMode":"Manual","listings":{"example":"preserved"},"applicationPackages":[{"architecture":"x64","version":"1.3.0.0","fileStatus":"Uploaded"}]}'
$pending = $null
$status = 'PreProcessing'
& $submit
if ($calls.Count -ne 3) { throw 'Access check attempted a write' }
function Assert-Blocked($message, $maxCalls = 0) {
    $calls.Clear()
    try { & $submit -Publish } catch {
        if ($_.Exception.Message -like $message -and $calls.Count -le $maxCalls) { return }
        throw
    }
    throw "Expected failure: $message"
}
$buildHash = $env:REBIND_RECORD_SHA256
$env:REBIND_RECORD_SHA256 = $null
Assert-Blocked 'Release record digest*'
$env:REBIND_RECORD_SHA256 = $buildHash
$pending = @{ id = 3 }
Assert-Blocked 'A submission already exists*' 2
$pending = $null
$env:GITHUB_REF_NAME = 'v1.4.0'
$fileVersion = '1.4.0.0'
Assert-Blocked 'Retired version*'
$fileVersion = '1.4.1.0'
$env:GITHUB_REF_NAME = 'v1.4.1-beta.1'
Assert-Blocked 'Expected a stable tag*'
$env:GITHUB_REF_NAME = 'v1.4.1'
$fixture = $fixture.Replace('1.3.0.0','1.4.1.0')
Assert-Blocked 'Increase the published version*' 3
$fixture = $fixture.Replace('1.4.1.0','1.3.0.0')
$record = Get-Content -Raw "$dist/Rebind.json" | ConvertFrom-Json -AsHashtable
foreach ($key in 'commit','run','version','packageSha256','exeSha256') {
    $changed = $record.Clone()
    $changed[$key] = 'different'
    $changed | ConvertTo-Json | Set-Content "$dist/Rebind.json"
    $env:REBIND_RECORD_SHA256 = (Get-FileHash "$dist/Rebind.json").Hash
    Assert-Blocked "Release record mismatch for $key."
}
$record | ConvertTo-Json | Set-Content "$dist/Rebind.json"
$env:REBIND_RECORD_SHA256 = $buildHash
$checksum = Get-Content -Raw "$dist/Rebind.exe.sha256"
Set-Content "$dist/Rebind.exe.sha256" 'invalid'
Assert-Blocked 'Incorrect portable checksum.'
Set-Content "$dist/Rebind.exe.sha256" $checksum -NoNewline
Set-Content "$dist/Rebind.exe" 'other executable'
Assert-Blocked 'Packaged and portable executables differ.'
Copy-Item "$payload/Rebind.exe" $dist -Force
$manifest.Package.Identity.Name = 'Rebind.LocalTest'
$manifest.Save("$payload/AppxManifest.xml")
Move-Item $package "$work/original.msix"
[IO.Compression.ZipFile]::CreateFromDirectory($payload, $package)
Assert-Blocked 'MSIX identity*'
Set-Content "$payload/Rebind.exe" 'same run, another build'
Copy-Item "$payload/Rebind.exe" $dist -Force
$manifest.Package.Identity.Name = 'DemonTech.Rebind'
$manifest.Save("$payload/AppxManifest.xml")
Move-Item $package "$work/preview.msix"
[IO.Compression.ZipFile]::CreateFromDirectory($payload, $package)
$null = & "$work/store/candidate.ps1" -Directory $dist -Record
Assert-Blocked 'Release record digest*'
$env:REBIND_RECORD_SHA256 = (Get-FileHash "$dist/Rebind.json").Hash
Write-Host 'PASS stale build from the same workflow run rejected before authentication'
Write-Host 'PASS wrong version, tag, source, run, hashes, executable and package identity rejected before submission'
$calls.Clear()
& $submit -Publish
if ($calls.Count -ne 8 -or $calls[6] -notlike 'Post */commit') { throw 'Incomplete submission' }
$status = 'CommitFailed'
try { & $submit -Publish } catch {
    if ($_.Exception.Message -notlike 'Review submission status*') { throw }
    [IO.Directory]::Delete($work, $true)
    Write-Host 'PASS Store submission safeguards'
    return
}
throw 'Expected a rejected commit to fail'
