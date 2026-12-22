# Run with pwsh in a separate process. No network or real credentials.
$ErrorActionPreference = 'Stop'
$env:TENANT_ID = [guid]::NewGuid()
$env:CLIENT_ID = $env:CLIENT_SECRET = 'fixture'
$env:GITHUB_REF_NAME = 'v1.4.0'
function Get-Item { @{ VersionInfo = @{ FileVersion = '1.4.0.0' } } }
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
                $update.applicationPackages[1].fileName -ne 'Rebind-1.4.0.0-x64-Store.msix' -or
                $update.listings.example -ne 'preserved') { throw 'Incorrect submission payload' }
        }
        'https://upload.invalid/package' { if ($Headers.Authorization -or !$InFile) { throw 'Invalid blob upload' } }
        '*/commit' { return }
        '*/status' { return @{ status = $status } }
        default { throw "Unexpected request $Uri" }
    }
}
$submit = "$PSScriptRoot/../store/submit.ps1"
$calls = [Collections.Generic.List[string]]::new()
$fixture = '{"id":"2","fileUploadUrl":"https://upload.invalid/package","targetPublishMode":"Manual","listings":{"example":"preserved"},"applicationPackages":[{"architecture":"x64","version":"1.3.0.0","fileStatus":"Uploaded"}]}'
$pending = $null
$status = 'PreProcessing'
& $submit
if ($calls.Count -ne 3) { throw 'Access check attempted a write' }
function Assert-Blocked($message) {
    $calls.Clear()
    try { & $submit -Publish } catch {
        if ($_.Exception.Message -like $message -and $calls.Count -le 3) { return }
        throw
    }
    throw "Expected failure: $message"
}
$pending = @{ id = 3 }
Assert-Blocked 'A submission already exists*'
$pending = $null
$env:GITHUB_REF_NAME = 'v1.4.0-beta.1'
Assert-Blocked 'Expected a stable tag*'
$env:GITHUB_REF_NAME = 'v1.4.0'
$fixture = $fixture.Replace('1.3.0.0','1.4.0.0')
Assert-Blocked 'Increase the published version*'
$fixture = $fixture.Replace('1.4.0.0','1.3.0.0')
$calls.Clear()
& $submit -Publish
if ($calls.Count -ne 8 -or $calls[6] -notlike 'Post */commit') { throw 'Incomplete submission' }
$status = 'CommitFailed'
try { & $submit -Publish } catch {
    if ($_.Exception.Message -notlike 'Review submission status*') { throw }
    Write-Host 'PASS Store submission safeguards'
    return
}
throw 'Expected a rejected commit to fail'
