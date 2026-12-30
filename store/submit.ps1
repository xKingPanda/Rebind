#requires -Version 7.4
param([switch]$Publish)

$ErrorActionPreference = 'Stop'
if ($Publish) {
    $dist = "$PSScriptRoot/../dist"
    $candidate = & "$PSScriptRoot/candidate.ps1" -Directory $dist
    $version = [version]$candidate.version
    if ($env:GITHUB_REF_NAME -cne ('v' + $version.ToString(3))) {
        throw 'Expected a stable tag matching the packaged version.'
    }
}
$api = 'https://manage.devcenter.microsoft.com/v1.0/my/applications/9MZ84BWPNXCL'
foreach ($name in 'TENANT_ID','CLIENT_ID','CLIENT_SECRET') {
    if (![Environment]::GetEnvironmentVariable($name)) { throw "Missing STORE_$name in microsoft-store." }
}
$tenant = [guid]$env:TENANT_ID
$token = Invoke-RestMethod -Method Post -Uri "https://login.microsoftonline.com/$tenant/oauth2/token" -Body @{
    grant_type = 'client_credentials'
    client_id = $env:CLIENT_ID
    client_secret = $env:CLIENT_SECRET
    resource = 'https://manage.devcenter.microsoft.com'
}
if (!$token.access_token) { throw 'Microsoft authentication failed.' }
$auth = @{ Authorization = "Bearer $($token.access_token)" }
$app = Invoke-RestMethod -Uri $api -Headers $auth
if ($app.pendingApplicationSubmission) { throw 'A submission already exists. Resolve it before retrying.' }
$live = $app.lastPublishedApplicationSubmission.id
if (!$live) { throw 'No published Rebind submission found.' }
$current = Invoke-RestMethod -Uri "$api/submissions/$live" -Headers $auth
function Get-SinglePackage($submission) {
    $packages = @($submission.applicationPackages)
    if ($packages.Count -ne 1 -or $packages[0].architecture -ne 'x64' -or !$packages[0].version) {
        throw 'Expected one x64 package. Review the Store configuration.'
    }
    return $packages[0]
}
$previous = Get-SinglePackage $current
Write-Host "Published Rebind version: $($previous.version)"
if (!$Publish) { return }

if ($version -le [version]$previous.version) { throw 'Increase the published version before submitting.' }
$file = $candidate.package
$zip = Join-Path ([IO.Path]::GetTempPath()) "$([guid]::NewGuid()).zip"
Compress-Archive -LiteralPath "$dist/$file" -DestinationPath $zip
try {
    $draft = Invoke-RestMethod -Uri "$api/submissions" -Headers $auth -Method Post -ContentType 'application/json'
    if (!$draft.id -or !$draft.fileUploadUrl) { throw 'Incomplete submission response.' }
    $url = "$api/submissions/$($draft.id)"
    Write-Host "Created Store submission $($draft.id)"
    $old = Get-SinglePackage $draft
    if ($old.version -ne $previous.version) { throw 'Published package changed during release.' }
    $old.fileStatus = 'PendingDelete'
    $draft.applicationPackages += @{
        fileName = $file
        fileStatus = 'PendingUpload'
        minimumDirectXVersion = 'None'
        minimumSystemRam = 'None'
    }
    $draft.targetPublishMode = 'Immediate'
    $json = ConvertTo-Json $draft -Depth 100 -Compress -WarningAction Stop
    $null = Invoke-RestMethod -Uri $url -Headers $auth -Method Put -ContentType 'application/json; charset=utf-8' -Body $json
    try {
        $null = Invoke-RestMethod -Uri $draft.fileUploadUrl -Method Put -InFile $zip -Headers @{'x-ms-blob-type'='BlockBlob'} -ContentType 'application/zip'
    } catch { throw 'Package upload failed. Check the pending submission before retrying.' }
    $null = Invoke-RestMethod -Uri "$url/commit" -Headers $auth -Method Post -ContentType 'application/json'
    for ($i = 0; $i -lt 30; $i++) {
        $result = Invoke-RestMethod -Uri "$url/status" -Headers $auth
        Write-Host "Submission $($draft.id): $($result.status)"
        if ($result.status -in 'PreProcessing','Certification','Publishing','Published','PendingCertification','PendingPublishing') { return }
        if ($result.status -notin 'CommitStarted','CommitPending','PendingCommit') { throw 'Review submission status in Partner Center.' }
        Start-Sleep -Seconds 15
    }
    throw 'Commit still processing. Check Partner Center before retrying.'
} finally {
    Remove-Item -LiteralPath $zip
}
