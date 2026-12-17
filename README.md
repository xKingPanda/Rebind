# Rebind

Fix inline furigana, stray spaces and broken lines in Japanese EPUBs. Rebind runs locally on Windows and keeps the original book.

**[Download Rebind.exe for Windows](https://github.com/xKingPanda/Rebind/releases/latest/download/Rebind.exe)** · [Release notes and SHA-256 checksum](https://github.com/xKingPanda/Rebind/releases/latest)

One portable file. No installer or Calibre needed for EPUBs. Requires 64-bit Windows 10 or 11 with .NET Framework 4.8. The executable is unsigned.

![Rebind in dark mode with a drop zone and Choose a book button](tests/dark.png)

## Clean a book

1. Download **Rebind.exe** above and double-click it.
2. Drop one EPUB into the window or select **Choose a book**.
3. Select **Show in folder** to find **Title (cleaned).epub** beside your original. Rebind numbers additional copies. If no fixes match, it leaves the folder unchanged.

For Kindle, add the cleaned EPUB to Calibre, check a few passages, then transfer it in a format your device supports. AZW3 preserved ruby in our conversion tests.

![Completed cleanup](tests/done.png)

Use the sun or moon button to switch themes. Rebind remembers your preference.

## What Rebind checks

| Example | Result |
| --- | --- |
| 東京《とうきょう》 | The reading becomes a ruby annotation on 東京. |
| 漢字（かんじ） | Rebind checks the book for evidence that parentheses mark readings. |
| 読ん`<br/>`だ | Rebind joins the broken word into 読んだ. |
| Images, covers and scans in EPUBs | Rebind copies the image files unchanged. It does not perform OCR. |

Ruby-aware readers typically place furigana above horizontal text or to the right of vertical text. Rebind can also recover readings separated by empty links in converted books. It uses nearby markup, readings elsewhere in the book and a small built-in vocabulary. It preserves preformatted passages and recognized poetry blocks.

## Limits

- Check unmarked poetry, ambiguous readings and intentional line breaks. Rebind cannot reliably separate unmarked text like 東京とうきょう. It does not reconstruct the original print layout.
- For DRM-free AZW, AZW3 and MOBI input, install [Calibre](https://calibre-ebook.com/download_windows) in the default 64-bit Program Files location. Calibre converts these files to EPUB first and may change formatting or images. Use the original EPUB for image preservation.
- Rebind expects readable XHTML. It cannot remove DRM or repair every damaged file. Use a local folder where you can save copies.

[Report a problem](https://github.com/xKingPanda/Rebind/issues/new) with your Windows version, file format, and a short invented example of the formatting issue. Please keep private files and copyrighted books out of public issues.

## Build and test

Run these commands from the repository root on Windows with PowerShell 7. The build uses the .NET Framework compiler that ships with Windows.

```powershell
.\src\build.cmd
.\tests\window.ps1
.\tests\rejections.ps1
.\tests\calibre.ps1
```

The window test creates a synthetic Japanese EPUB in a temporary folder, checks the original hash and repeated cleanup, and simulates WPF drops. The Calibre test also runs the compiled cleanup engine under .NET Framework and checks that AZW3 conversion preserves the sample reading. It requires Calibre on PATH and in the default installation folder. Neither test transfers files to a device.

To test a folder of Japanese-titled EPUBs, run the command below with a local folder path. Leave out `-Convert` to skip the Calibre round trip.

```powershell
.\tests\library.ps1 -Folder 'C:\Books' -Convert
```

The test works on temporary copies and deletes them after each book. The three counts show HTML files, reading repairs and spacing repairs. It checks that original hashes, text apart from spacing and reading delimiters, links and assets stay intact. The conversion test compares the reading strings before and after AZW3 conversion. It cannot judge pronunciation, placement or the appearance of scanned pages.
