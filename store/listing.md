# Rebind 1.4.2 for the Microsoft Store

English (United States) · DemonTech · Productivity · Books + reference

This is the English listing for [Rebind 1.4.2 in the Microsoft Store](https://apps.microsoft.com/detail/9MZ84BWPNXCL). See [issue #34](https://github.com/xKingPanda/Rebind/issues/34) for the publication and upgrade checks.

## What's new in 1.4.2

Rebind 1.4.2 no longer converts AZW, AZW3 or MOBI files through Calibre. If you have a DRM-free EPUB edition, open that file instead.

- Compare the original passage with the cleaned text or see a Japanese reading above the kanji.
- Clean up FB2 books and standalone HTML, HTM and XHTML pages.
- Retry one failed book without repeating the batch.
- Join consecutive breaks in prose while preserving marked lists and verse.
- Restore adjacent furigana and leave incomplete reading markers alone.
- Avoid extra copies when the same file appears twice in a batch.

## Short description

Fix broken lines and spacing in English and Japanese ebooks. Restore furigana, compare passages and keep your originals. Works offline.

## Description

Rebind joins sentences split across lines, removes stray spaces and turns Japanese readings into furigana.

Drop one book or a whole batch into Rebind. It works offline and saves each corrected copy beside the original. If a book needs no changes, Rebind skips the extra copy.

In Japanese EPUBs, Rebind can turn 東京《とうきょう》 into 東京 with the reading とうきょう above it. It uses readings already in the book and leaves notes in parentheses alone. Your ebook reader controls how furigana appear.

When examples are available, compare up to three passages per book. Select View changes for one book or Changes beside a book in a batch. Show in folder takes you to the saved copy. If a file was moved, put it back and retry just that book.

Supported files

- EPUB for English and Japanese spacing, broken lines and furigana
- Uncompressed FictionBook 2 (FB2) for prose spacing
- Standalone UTF-8 HTML, HTM and XHTML pages for spacing and broken lines. Use well-formed pages with both HTML and body tags.

Use DRM-free books. Rebind no longer converts AZW, AZW3 or MOBI files. Check a few pages for intentional spacing and line breaks before transferring a book.

No account is required. Rebind does not upload your books.

## Product features

- Compare original and cleaned passages
- Format existing Japanese readings as furigana in EPUBs
- Clean several books at once, even in different formats
- Retry a single file or stop after the current book
- Find each cleaned copy in File Explorer
- Work offline in light or dark mode

## Listing fields

| Field | Value |
| --- | --- |
| Keywords | EPUB cleanup, ebook formatting, furigana, Japanese reading, line breaks, FB2, spacing |
| Website | [Rebind](https://github.com/xKingPanda/Rebind) |
| Support | [Issue tracker](https://github.com/xKingPanda/Rebind/issues) |
| Privacy | [Privacy policy](../docs/privacy.md). The Store app keeps the theme under local app data. |
| Artwork | [300 × 300 app tile](Screenshots/1.4.2/AppTile.png) and [1920 × 1080 hero](Screenshots/1.4.2/Hero.png). The existing poster and box art were retained. |

## Desktop screenshots

Each screenshot is a 1920 × 1080 PNG. The captions are separate Store fields. The order below matches the final export.

| Screenshot | Caption |
| --- | --- |
| [01 Line breaks](Screenshots/1.4.2/01-Line-breaks.png) | Compare the original sentence with the saved copy after Rebind joins a broken line and removes stray spaces. |
| [02 Furigana](Screenshots/1.4.2/02-Furigana.png) | See とうきょう above 東京. Rebind uses the reading already in the EPUB. |
| [03 Choose books](Screenshots/1.4.2/03-Choose-books.png) | Drop books into Rebind or choose files from your PC. |
| [04 Saved copy](Screenshots/1.4.2/04-Saved-copy.png) | See how many fixes Rebind made, then find the cleaned copy beside the original. |
| [05 Retry](Screenshots/1.4.2/05-Retry.png) | Restore a missing file and retry just that book. The unchanged EPUB needs no extra copy. |
| [06 Batch](Screenshots/1.4.2/06-Batch.png) | Check the results for an FB2 book and an HTML page in the same batch. |

## Reviewer walkthrough

Save the [1.4.2 sample](https://raw.githubusercontent.com/xKingPanda/Rebind/v1.4.2/store/Sample.epub) in an empty, writable folder. Rebind works offline without an account, Calibre or administrator rights.

1. Open Rebind from Start. Select **Choose books** and open **Sample.epub**. Expect five spacing fixes and one furigana fix.
2. Choose **View changes**. Check the joined sentence, then choose **Next** to see とうきょう above 東京.
3. Choose **Back to results**, then **Show in folder**. Explorer should select **Sample (cleaned).epub** beside the original.
4. Drop the cleaned copy into Rebind. Expect **No changes found** and no extra file.
5. Change the theme, close Rebind and reopen it. The theme should persist.

## Why Rebind uses runFullTrust

Rebind is a WPF desktop app that runs under the signed-in user's account. It uses .NET Framework file APIs to open books the user selects, create temporary files and save cleaned copies beside the originals. Show in folder uses the Windows shell to locate and select the saved file in File Explorer. Rebind does not request administrator privileges or install a background service. Version 1.4.2 no longer launches Calibre or converts AZW, AZW3 or MOBI files.
