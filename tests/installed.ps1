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
    [DllImport("user32.dll")]
    public static extern IntPtr GetShellWindow();

    public static uint Start(string id, string args) {
        uint pid;
        ((IActivationManager)new ActivationManager()).ActivateApplication(id, args, 0, out pid);
        return pid;
    }
}
'@
function Find-Element($process, $label) {
    $condition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $label)
    $limit = [DateTime]::UtcNow.AddSeconds(20)
    do {
        Start-Sleep -Milliseconds 200
        $process.Refresh()
        if ($process.HasExited) { throw 'Packaged process exited early' }
        if ($process.MainWindowHandle -eq [IntPtr]::Zero) { continue }
        $root = [Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
        $element = $root.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition)
        if ($element -and !$element.Current.IsOffscreen) { return $element }
    } while ([DateTime]::UtcNow -lt $limit)
    throw "Could not find $label"
}
function Invoke-Button($process, $label) {
    $button = Find-Element $process $label
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}
function Test-Reveal($process, $path) {
    $null = Find-Element $process 'Show in folder'
    if ([PackageLaunch]::GetShellWindow() -eq [IntPtr]::Zero) {
        Write-Warning 'No desktop shell on this runner. Check Explorer selection on an installed desktop build.'
        return
    }
    $shell = New-Object -ComObject Shell.Application
    Invoke-Button $process 'Show in folder'
    $limit = [DateTime]::UtcNow.AddSeconds(15)
    $sawFolder = $false
    $selected = 0
    $itemCount = 0
    $foundBook = $false
    do {
        Start-Sleep -Milliseconds 250
        $windows = $shell.Windows()
        for ($i = 0; $i -lt $windows.Count; $i++) {
            $folder = $windows.Item($i)
            if ($folder.Document.Folder.Self.Path -ne (Split-Path -Parent $path)) { continue }
            $sawFolder = $true
            $itemCount = $folder.Document.Folder.Items().Count
            $items = $folder.Document.SelectedItems()
            $selected = $items.Count
            $matched = $selected -eq 1 -and $items.Item(0).Path -eq $path
            if (!$matched -and $itemCount -eq 2) {
                $root = [Windows.Automation.AutomationElement]::FromHandle([IntPtr]$folder.HWND)
                $condition = [Windows.Automation.PropertyCondition]::new(
                    [Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ListItem)
                $list = $root.FindAll([Windows.Automation.TreeScope]::Descendants, $condition)
                foreach ($entry in $list) {
                    if ($entry.Current.Name -notin 'Sample (cleaned)', 'Sample (cleaned).epub') { continue }
                    $foundBook = $true
                    $matched = $entry.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected
                    if ($matched) { break }
                }
            }
            if ($matched) {
                $folder.Quit()
                Write-Host "PASS File Explorer selected the saved sample beside the original (Shell count $selected, UI Automation checked $foundBook)"
                return
            }
        }
    } while ([DateTime]::UtcNow -lt $limit)
    throw "File Explorer did not select the cleaned copy. Windows $($windows.Count), folder found $sawFolder, items $itemCount, sample visible $foundBook, selected $selected."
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
    $books = New-Item -ItemType Directory -Path "$work\Sample books"
    $sample = Join-Path $books.FullName 'Sample.epub'
    $cleaned = Join-Path $books.FullName 'Sample (cleaned).epub'
    Copy-Item -LiteralPath "$PSScriptRoot\..\store\Sample.epub" -Destination $sample
    $originalHash = (Get-FileHash -LiteralPath $sample).Hash
    foreach ($launch in 1,2) {
        $path = if ($launch -eq 1) { $sample } else { $cleaned }
        $process = Get-Process -Id ([PackageLaunch]::Start($appId, ('"' + $path + '"')))
        try {
            if ($launch -eq 1) {
                Invoke-Button $process 'Switch to dark mode'
                Invoke-Button $process 'View changes to Sample.epub'
                $null = Find-Element $process 'The train left Tokyo, and the city slipped away.'
                Invoke-Button $process 'Next example'
                $null = Find-Element $process 'Furigana'
                Invoke-Button $process 'Back to results'
                Test-Reveal $process $cleaned
                $savedHash = (Get-FileHash -LiteralPath $cleaned).Hash
            } else {
                $null = Find-Element $process 'No changes found'
                if ((Get-FileHash -LiteralPath $cleaned).Hash -ne $savedHash -or
                    @(Get-ChildItem -LiteralPath $books.FullName -Filter '*.epub').Count -ne 2) {
                    throw 'The second launch changed or duplicated the saved book.'
                }
            }
            $null = Find-Element $process 'Switch to light mode'
        } finally {
            if (!$process.HasExited -and (!$process.CloseMainWindow() -or !$process.WaitForExit(10000))) { throw 'Close failed' }
        }
    }
    if ((Get-FileHash -LiteralPath $sample).Hash -ne $originalHash) { throw 'The sample changed.' }
    Write-Host 'PASS installed sample cleanup, both comparison pages, return to results and unchanged second pass'
    if (Test-Path (Join-Path $installed.InstallLocation 'Rebind.theme.txt')) { throw 'Portable setting found in package' }
    Write-Host "PASS installed $($installed.Version) theme survived relaunch with no portable preference"
} finally {
    if ($installed) { Remove-AppxPackage -Package $installed.PackageFullName -ErrorAction Continue }
    if ($trusted) { Remove-Item -LiteralPath "Cert:\LocalMachine\TrustedPeople\$($cert.Thumbprint)" }
    Remove-Item -LiteralPath "Cert:\CurrentUser\My\$($cert.Thumbprint)" -DeleteKey
}
