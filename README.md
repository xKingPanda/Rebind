<h1 align="center">
  <img src="docs/rebind.svg" width="68" height="68" alt=""><br>
  Rebind
</h1>

<p align="center">
  Fix broken lines, spacing and furigana in English and Japanese ebooks.<br>
  Clean one book or a whole batch offline. Your originals stay untouched.
</p>

<p align="center">
  <a href="https://github.com/xKingPanda/Rebind/releases/latest/download/Rebind.exe"><strong>Download portable Rebind.exe</strong></a><br>
  <sub>Free · Windows 10 or 11 · 64-bit · .NET Framework 4.8</sub>
</p>

<p align="center">
  <sub>The portable app is unsigned. Windows SmartScreen may show a warning.</sub><br>
  <a href="https://apps.microsoft.com/detail/9MZ84BWPNXCL">Microsoft Store edition (1.3.0)</a> · <a href="#supported-formats">Compare formats</a>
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

If a book needs no changes, Rebind skips the copy. If one file fails, the rest of the batch keeps going. In portable 1.4.2, fix the problem and choose **Retry** beside the failed book. Rebind checks just that file.

## Taking Rebind to another PC

Portable 1.4.2 creates `Rebind.theme.txt` beside `Rebind.exe` the first time you change the theme. Close Rebind and move both files together to keep your preference. To reset it, delete the theme file. Each folder has its own setting. If the folder is read-only, theme changes last only until you close Rebind. You can still clean books in a writable folder.

Older portable versions used local app data. The new portable build starts in light mode unless you bring a theme file. It leaves the old preference untouched. The Microsoft Store version continues using your Windows profile.

Rebind stages cleaned copies beside your books. See [files and cleanup](docs/privacy.md#files-on-your-computer) for details.

## What changes

Both examples come from [The Morning Train](https://github.com/xKingPanda/Rebind/raw/refs/heads/main/store/Sample.epub), a short bilingual sample you can try without using your own books.

| Original EPUB | Cleaned EPUB |
| --- | --- |
| The &nbsp; train left Tokyo ,<br>and the city slipped away . | The train left Tokyo, and the city slipped away. |
| 列車は｜東京《とうきょう》 を出た。 | 列車は<ruby>東京<rt>とうきょう</rt></ruby>を出た。 |

Portable 1.4.2 keeps parenthetical notes such as `予定（たぶん）` in the sentence. It formats explicit readings such as `東京《とうきょう》`. Your ebook reader controls how furigana appear. Check a few pages for intentional line breaks before transferring a book.

### Inspect the saved copy in portable 1.4.2

Choose **View changes** after cleaning a book, or **Changes** beside a saved book in a batch. Use **Previous** and **Next** or the arrow keys. Press **Esc** to return to the results.

| Joined sentence | Restored furigana |
| --- | --- |
| ![The sample train sentence before and after fixing a broken line](docs/english-light.png) | ![The reading for Tokyo appears above the kanji in the cleaned copy](docs/furigana-dark.png) |

Rebind shows up to three examples from the current cleanup. Some changes, such as a style repair, have no text example. **Show in folder** still points to the saved file. If a file moved, put it back and select **Retry**, or choose it at its new location.

## Supported formats

**Upgrading from 1.3.0?** Portable 1.4.2 no longer runs Calibre. For AZW, AZW3 or MOBI input, use the [previous portable release](https://github.com/xKingPanda/Rebind/releases/tag/v1.3.0) or supply an EPUB.

| Input | Store 1.3.0 | Portable 1.4.2 |
| --- | --- | --- |
| EPUB | Preserves the original images | Preserves the original images |
| FictionBook 2 | Unsupported | Cleans prose spacing in uncompressed FB2 files and saves a UTF-8 copy |
| HTML, HTM and XHTML | Unsupported | Cleans UTF-8 paragraphs and leaves linked files in place |
| AZW, AZW3 and MOBI | Uses Calibre to convert compatible DRM-free books to EPUB | Unsupported. The original stays unchanged. |

For standalone web pages, use complete documents with explicit `html` and `body` tags and balanced elements.

## Releases

[Portable 1.4.2](docs/releases/1.4.2.md) adds comparisons, individual retries and support for more file types. [Store 1.3.0](docs/releases/1.3.0.md) remains available separately. The screenshots above show the portable version.

## Help and development

[![Windows CI and release](https://github.com/xKingPanda/Rebind/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/xKingPanda/Rebind/actions/workflows/windows.yml)

[Report a problem or suggest a change](https://github.com/xKingPanda/Rebind/issues/new/choose) · [Build and test Rebind](docs/development.md) · [Release process](store/README.md)

If a passage looks wrong, use an invented example that shows the problem. Issues are public. Leave out personal details, file paths and private books.
