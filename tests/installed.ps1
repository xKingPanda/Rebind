# Windows PowerShell on a disposable GitHub-hosted Windows runner only.
param([Parameter(Mandatory)][string]$Package, [Parameter(Mandatory)][string]$SignTool)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'The installation test requires a disposable hosted runner.'
}
if (Get-AppxPackage -Name DemonTech.Rebind) { throw 'Unexpected existing installation' }
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type @'
using System;
using System.Runtime.InteropServices;
[ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
class ActivationManager {}
[ComImport, Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IActivationManager {
    void ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string id,
        [MarshalAs(UnmanagedType.LPWStr)] string args, uint flags, out uint pid);
}
public static class PackageLaunch {
    public static uint Start(string id) {
        uint pid;
        ((IActivationManager)new ActivationManager()).ActivateApplication(id, null, 0, out pid);
        return pid;
    }
}
'@
function Find-ThemeButton($process, $label) {
    $condition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $label)
    $limit = [DateTime]::UtcNow.AddSeconds(20)
    do {
        Start-Sleep -Milliseconds 200
        $process.Refresh()
        if ($process.HasExited) { throw 'Packaged process exited early' }
        if ($process.MainWindowHandle -eq [IntPtr]::Zero) { continue }
        $root = [Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
        $button = $root.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition)
        if ($button) { return $button }
    } while ([DateTime]::UtcNow -lt $limit)
    throw "Could not find $label"
}
$work = New-Item -ItemType Directory -Path "$env:RUNNER_TEMP\rebind-$([guid]::NewGuid())"
$copy = Join-Path $work.FullName 'test.msix'
Copy-Item -LiteralPath $Package -Destination $copy
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=4B3EB41D-1A54-4DC0-86A8-A80A75B80277' -CertStoreLocation Cert:\CurrentUser\My -KeyExportPolicy NonExportable -NotAfter (Get-Date).AddHours(1)
try {
    & $SignTool sign /fd SHA256 /sha1 $cert.Thumbprint $copy
    if ($LASTEXITCODE) { throw 'Test signing failed' }
    $public = Export-Certificate -Cert $cert -FilePath "$work\test.cer"
    $trusted = Import-Certificate -FilePath $public.FullName -CertStoreLocation Cert:\LocalMachine\TrustedPeople
    Add-AppxPackage -Path $copy
    $installed = Get-AppxPackage -Name DemonTech.Rebind
    if (!$installed -or $installed.InstallLocation -eq '') { throw 'Package missing' }
    $appId = $installed.PackageFamilyName + '!Rebind'
    $exe = Join-Path $installed.InstallLocation 'Rebind.exe'
    if ((Get-FileHash $exe).Hash -ne (Get-FileHash (Join-Path (Split-Path $Package) 'unpacked\Rebind.exe')).Hash) {
        throw 'Installed binary differs from the candidate'
    }
    foreach ($launch in 1,2) {
        $process = Get-Process -Id ([PackageLaunch]::Start($appId))
        if ($launch -eq 1) {
            $toggle = Find-ThemeButton $process 'Switch to dark mode'
            $toggle.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
        }
        $null = Find-ThemeButton $process 'Switch to light mode'
        if (!$process.CloseMainWindow() -or !$process.WaitForExit(10000)) { throw 'Close failed' }
    }
    if (Test-Path (Join-Path $installed.InstallLocation 'Rebind.theme.txt')) { throw 'Portable setting found in package' }
    Write-Host "PASS installed $($installed.Version) theme survived relaunch with no portable preference"
} finally {
    if ($installed) { Remove-AppxPackage -Package $installed.PackageFullName -ErrorAction Continue }
    if ($trusted) { Remove-Item -LiteralPath "Cert:\LocalMachine\TrustedPeople\$($cert.Thumbprint)" }
    Remove-Item -LiteralPath "Cert:\CurrentUser\My\$($cert.Thumbprint)" -DeleteKey
}
