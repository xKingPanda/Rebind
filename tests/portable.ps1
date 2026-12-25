param([switch]$CheckDirectory)
$ErrorActionPreference = 'Stop'
$work = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "Rebind-portable-$([guid]::NewGuid())")).FullName
$profilePath = "$work\profile\Rebind"
$first = "$work\First app"
$second = "$work\Second app"
$moved = "$work\Moved app"
$oldLocal = $env:LOCALAPPDATA
Push-Location $work
try {
    New-Item -ItemType Directory -Path $profilePath, $first, $second | Out-Null
    $env:LOCALAPPDATA = "$work\profile"
    [IO.File]::WriteAllText("$profilePath\theme.txt", 'dark')
    Copy-Item "$PSScriptRoot\..\Rebind.exe" $first
    $fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    & "$fx\csc.exe" /nologo "/lib:$fx\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll "/r:$first\Rebind.exe" "/out:$first\Portable.exe" "$PSScriptRoot\Portable.cs"
    if ($LASTEXITCODE) { throw 'Portable test compile failed' }
    Copy-Item "$first\*.exe" $second
    function Test-PortableTheme($folder, $expected, $saved) {
        & "$folder\Portable.exe" $expected @args
        if ($LASTEXITCODE) { throw "Portable launch failed in $folder" }
        $file = "$folder\Rebind.theme.txt"
        if ($saved) {
            if ([IO.File]::ReadAllText($file) -ne $saved) { throw 'Wrong saved preference' }
        } elseif (Test-Path -LiteralPath $file) { throw 'Settings created on startup' }
        if ([IO.File]::ReadAllText("$profilePath\theme.txt") -ne 'dark') { throw 'Profile changed' }
    }
    Test-PortableTheme $first light $null
    Test-PortableTheme $first light dark toggle
    Move-Item -LiteralPath $first -Destination $moved
    Test-PortableTheme $moved dark dark
    Test-PortableTheme $second light $null
    Test-PortableTheme $second light dark toggle
    Test-PortableTheme $second dark light toggle
    (Get-Item "$moved\Rebind.theme.txt").IsReadOnly = $true
    Copy-Item "$PSScriptRoot\Sample.epub" $work
    Test-PortableTheme $moved dark dark toggle "$work\Sample.epub"
    Test-PortableTheme $moved dark dark
    if (Test-Path "$work\Rebind.theme.txt") { throw 'Settings written in the working directory' }
    if ($CheckDirectory -or $env:GITHUB_ACTIONS -eq 'true') {
        $locked = New-Item -ItemType Directory -Path "$work\Read only"
        Copy-Item "$second\*.exe" $locked.FullName
        $originalAcl = Get-Acl -LiteralPath $locked.FullName
        $limited = Get-Acl -LiteralPath $locked.FullName
        $user = [Security.Principal.WindowsIdentity]::GetCurrent().User
        $limited.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($user, 'CreateFiles', 'Deny'))
        try {
            Set-Acl -LiteralPath $locked.FullName -AclObject $limited
            try {
                [IO.File]::WriteAllText("$locked\probe.txt", 'probe')
                throw 'Test directory unexpectedly allowed writes'
            } catch [UnauthorizedAccessException] { }
            Copy-Item "$work\Sample.epub" "$work\Writable.epub"
            Test-PortableTheme $locked.FullName light $null toggle "$work\Writable.epub"
            Test-PortableTheme $locked.FullName light $null
            if (!(Test-Path -LiteralPath "$work\Writable (cleaned).epub")) { throw 'Missing cleaned copy' }
            'PASS read-only application directory, session-only theme and writable book folder'
        } finally {
            Set-Acl -LiteralPath $locked.FullName -AclObject $originalAcl
        }
    }
    'PASS portable preferences, folder move, independent copies, read-only settings and cleanup'
} finally {
    $env:LOCALAPPDATA = $oldLocal
    Pop-Location
    $tempRoot = [IO.Path]::GetFullPath($env:TEMP).TrimEnd('\')
    if ((Split-Path $work) -eq $tempRoot -and (Split-Path $work -Leaf) -like 'Rebind-portable-*') {
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}
