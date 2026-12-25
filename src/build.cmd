@echo off
setlocal
cd /d "%~dp0.."
set fx=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%fx%\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:src\Rebind.ico /out:Rebind.exe /lib:"%fx%\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.IO.Compression.dll,System.Xml.Linq.dll src\App.cs src\Book.cs src\FictionBook.cs src\HtmlBook.cs src\ReadingIndex.cs src\TextFix.cs src\Ui.cs
exit /b %errorlevel%
