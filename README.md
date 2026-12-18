<h1 align="center">
  <img src="docs/rebind.svg" width="68" height="68" alt=""><br>
  Rebind
</h1>

<p align="center">
  Fix broken lines, spacing and furigana in English and Japanese ebooks.<br>
  Clean one book or a whole batch offline. Your originals stay untouched.
</p>

<p align="center">
  <a href="https://github.com/xKingPanda/Rebind/releases/latest/download/Rebind.exe"><img src="docs/download.svg" width="268" height="52" alt="Download Rebind.exe for Windows"></a><br>
  <sub>Windows 10 or 11 · 64-bit · .NET Framework 4.8 · No installer</sub>
</p>

<p align="center">
  <a href="https://github.com/xKingPanda/Rebind/releases/latest">Release notes and checksum</a> ·
  <a href="https://github.com/xKingPanda/Rebind/raw/refs/heads/main/store/Sample.epub">Try a sample EPUB</a> ·
  <a href="docs/privacy.md">Privacy</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/dark.png">
    <img src="docs/home.png" width="528" alt="Rebind window with a drop area and a Choose books button">
  </picture>
</p>

## Clean your first book

1. Open **[Rebind.exe](https://github.com/xKingPanda/Rebind/releases/latest/download/Rebind.exe)**. The portable download is unsigned, so Windows SmartScreen may show an unrecognized app warning.
2. Drop your EPUBs onto the window or select **Choose books**.
3. Select **Show in folder** to find the cleaned copy beside the original. For example, `Novel.epub` becomes `Novel (cleaned).epub`.

If a book needs no changes, Rebind skips the copy. If one file fails, the rest of the batch keeps going.

## What changes

Both examples come from [The Morning Train](https://github.com/xKingPanda/Rebind/raw/refs/heads/main/store/Sample.epub), a short bilingual sample you can try without using your own books.

| Original EPUB | Cleaned EPUB |
| --- | --- |
| The &nbsp; train left Tokyo ,<br>and the city slipped away . | The train left Tokyo, and the city slipped away. |
| 列車は｜東京《とうきょう》 を出た。 | 列車は<ruby>東京<rt>とうきょう</rt></ruby>を出た。 |

Rebind turns readings already in the text into furigana. Your ebook reader controls how they appear. Check a few pages for ambiguous readings or intentional line breaks before transferring a book.

## Supported formats

| Input | What you need |
| --- | --- |
| EPUB | Just Rebind. It preserves the original image files. |
| DRM-free AZW, AZW3 or MOBI | Install [Calibre](https://calibre-ebook.com/download_windows) in its default Windows folder. Conversion to EPUB can change the layout or images. |

For Kindle, add the cleaned EPUB to [Calibre](https://calibre-ebook.com/download_windows) and send it to your device.

## Help and development

[Report a problem](https://github.com/xKingPanda/Rebind/issues/new) · [Build and test Rebind](docs/development.md)

If a passage looks wrong, include a short example of the original text and the result you expected. Issues are public, so leave out private file paths and full books.
