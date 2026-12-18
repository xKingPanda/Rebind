# Building Rebind

For Microsoft Store packaging, follow the [Store submission guide](../store/README.md).

Use 64-bit Windows and PowerShell 7. Run the following commands in the repository root. The build uses the .NET Framework compiler and writes Rebind.exe to the project folder.

```powershell
.\src\build.cmd
.\tests\window.ps1
.\tests\rejections.ps1
```

The window test creates sample EPUBs with English and Japanese paragraphs. It checks spacing, line breaks, ruby, image bytes, repeated cleanup and theme changes. It simulates file drops and startup arguments, including duplicates and a damaged book between valid files. The rejection tests cover malformed, encrypted and signed files.

To start a batch from PowerShell, pass each book as a separate argument.

```powershell
.\Rebind.exe 'C:\Books\First book.epub' 'C:\Books\Second book.epub'
```

## Conversion and library checks

Install [Calibre](https://calibre-ebook.com/download_windows) in the default location and make sure ebook-convert is on PATH for the conversion tests.

```powershell
.\tests\calibre.ps1
.\tests\library.ps1 -Folder 'C:\Books' -Convert
```

The library check uses temporary copies of EPUB files. It skips filenames containing `(cleaned)`. Omit `-Convert` to test EPUB cleanup alone.

Each row reports HTML files, reading fixes and spacing fixes. The test checks original file hashes, resources, references and text apart from whitespace and reading delimiters. It runs cleanup again to catch repeated edits. The optional AZW3 round trip compares the reading strings. Inspect the layout and the position of readings on your device separately.
