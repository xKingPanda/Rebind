<h1 align="center">
  <img src="docs/rebind.svg" width="68" height="68" alt=""><br>
  Rebind
</h1>

<p align="center">
  Fix broken lines, spacing and furigana in English and Japanese ebooks.<br>
  Clean one book or a whole batch offline. Your originals stay untouched.
</p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9MZ84BWPNXCL"><img src="https://get.microsoft.com/images/en-us%20dark.svg" width="161" height="44" alt="Get Rebind from the Microsoft Store"></a><br>
  <sub>Free · Windows 10 or 11 · 64-bit · .NET Framework 4.8</sub>
</p>

<p align="center">
  <a href="https://github.com/xKingPanda/Rebind/releases/latest/download/Rebind.exe">Download portable Rebind.exe</a> (unsigned)<br>
  <sub>Windows SmartScreen may show a warning for the portable version.</sub>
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

1. Open **Rebind** from the Start menu or run the portable **Rebind.exe**.
2. Drop your EPUBs onto the window or select **Choose books**.
3. Select **Show in folder** to find the cleaned copy beside the original. For example, `Novel.epub` becomes `Novel (cleaned).epub`.

If a book needs no changes, Rebind skips the copy. If one file fails, the rest of the batch keeps going. In the development build, fix the problem and choose **Retry** beside the failed book. Rebind checks the same file again and leaves the other results alone.

## Taking Rebind to another PC

In the development build, the portable app creates `Rebind.theme.txt` beside `Rebind.exe` the first time you change the theme. Close Rebind and move both files together to keep your preference. To reset it, delete the theme file. Each folder has its own setting. If the folder is read-only, theme changes last only until you close Rebind. You can still clean books in a writable folder.

Older portable versions used local app data. The new portable build starts in light mode unless you bring a theme file. It leaves the old preference untouched. The Microsoft Store version continues using your Windows profile.

Rebind stages cleaned copies beside your books. Kindle conversion still requires Calibre on each PC. The portable build also puts the intermediate EPUB beside the book. See [files and cleanup](docs/privacy.md#files-on-your-computer) for details.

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
| FictionBook 2 (.fb2), development build only | Fix English and Japanese prose spacing directly in a separate UTF-8 FB2 copy. No Calibre required. Compressed FB2 archives are unsupported. |
| HTML, HTM and XHTML, development build only | Fix spacing and broken lines in UTF-8 paragraphs. Use complete pages with explicit html and body tags and balanced elements. Rebind keeps the extension and leaves linked files in place. |
| DRM-free AZW, AZW3 or MOBI | Install [Calibre](https://calibre-ebook.com/download_windows) in its default Windows folder. Conversion to EPUB can change the layout or images. |

For Kindle, add the cleaned EPUB to [Calibre](https://calibre-ebook.com/download_windows) and send it to your device.

## Roadmap

[Rebind 1.3.0](https://github.com/xKingPanda/Rebind/releases/tag/v1.3.0) shipped on the Microsoft Store and GitHub. See [how we verified both downloads](docs/releases/1.3.0.md).

| Stage | Work |
| --- | --- |
| [Launch follow-up](https://github.com/xKingPanda/Rebind/milestone/1) | Share English and Japanese examples with readers and review first-book feedback. |
| [v1.4.0](https://github.com/xKingPanda/Rebind/milestone/2) | [Release candidate](docs/releases/1.4.0.md) with FB2 and HTML cleanup, single-book retries and portable settings. |

## Help and development

[![Windows CI and release](https://github.com/xKingPanda/Rebind/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/xKingPanda/Rebind/actions/workflows/windows.yml)

[Report a problem or suggest a change](https://github.com/xKingPanda/Rebind/issues/new/choose) · [Build and test Rebind](docs/development.md) · [Release process](store/README.md)

If a passage looks wrong, use an invented example that shows the problem. Issues are public. Leave out personal details, file paths and private books.
