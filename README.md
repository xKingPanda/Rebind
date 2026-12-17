# Rebind

Rebind cleans up English and Japanese ebooks on Windows. Drop in one or more books to fix stray spaces, broken lines and inline furigana.

**[Download Rebind.exe](https://github.com/xKingPanda/Rebind/releases/latest/download/Rebind.exe)** · [Release notes and checksum](https://github.com/xKingPanda/Rebind/releases/latest)

![Rebind in dark mode](docs/dark.png)

## Using Rebind

Open **Rebind.exe** and drop books onto the window. You can also click **Choose books** and select multiple files with Ctrl or Shift.

Rebind processes one book at a time. If a book fails, Rebind continues with the next one. Scroll through the results to see which files were saved, unchanged or skipped because of an error.

![Batch results with a saved book, an error and an unchanged book](docs/batch.png)

Click **Show in folder** beside a saved book to find the cleaned EPUB. Rebind keeps each original and saves copies in the same folder. If an EPUB needs no changes, Rebind skips the copy.

- In **English** prose, Rebind removes extra spaces between words and before punctuation. It also joins lines that break mid-sentence.
- In **Japanese** text, Rebind fixes gaps between characters and turns readings like 東京《とうきょう》 into furigana. Your reader controls where the reading appears.

Everything runs locally. Rebind leaves EPUB images alone. It can miss ambiguous readings or mistake a deliberate line break for a broken one, so check a few pages before transferring your book.

## Formats

EPUB works out of the box. For DRM-free AZW, AZW3 and MOBI files, install [Calibre](https://calibre-ebook.com/download_windows) in its default folder. Conversion to EPUB can change the layout or images.

To read on Kindle, add the cleaned EPUB to [Calibre](https://calibre-ebook.com/download_windows) and send it to your device.

Rebind is a portable, unsigned app for 64-bit Windows 10 and 11 with .NET Framework 4.8.

[Report an issue](https://github.com/xKingPanda/Rebind/issues/new) · [Build from source](docs/development.md)
