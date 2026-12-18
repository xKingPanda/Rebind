# Rebind for the Microsoft Store

Use the English listing for **Rebind** by **DemonTech**. The suggested category is **Productivity**.

## Short description

Fix spacing and broken lines in English and Japanese EPUBs. Turn inline readings into furigana and keep your original books.

## Description

Drop one or more EPUBs onto Rebind or select Choose books. Rebind cleans up English and Japanese ebooks offline, without an account. It never uploads your books.

In English prose, Rebind removes extra spaces and joins lines that break mid-sentence. In Japanese text, it closes gaps between characters and turns inline readings like 東京《とうきょう》 into furigana. Your ebook reader controls how the readings appear.

Rebind saves each corrected EPUB beside the original. If an EPUB needs no changes, Rebind skips the copy. Check the results for each book and select Show in folder to find a saved copy.

EPUB cleanup needs no extra software. To convert DRM-free AZW, AZW3, or MOBI books, install Calibre separately in its default Windows folder. Conversion can change images or layout. Check a few pages for ambiguous readings and intentional line breaks.

## Product features

- See which books Rebind saved, which needed no changes, and which failed.
- Stop a batch after the current book finishes.
- Turn Japanese inline readings into furigana.
- Keep the original and save changes in a separate EPUB.
- Switch between light and dark themes.

## Listing fields

| Field | Value |
| --- | --- |
| Language | English (United States) |
| [Keywords](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/add-additional-information) | EPUB cleanup, ebook formatting, Japanese, furigana, ruby text, spacing, line breaks |
| Support | https://github.com/xKingPanda/Rebind/issues |
| [Privacy policy](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/support-info) | Paste the [policy text](../docs/privacy.md) into Partner Center. Books and file paths can contain personal information. Disclose local access even though Rebind sends nothing to the developer. |
| Store logo | [AppTile.png](Screenshots/AppTile.png) |
| [Desktop screenshots](https://learn.microsoft.com/windows/apps/publish/publish-your-app/screenshots-and-images) | [Light and dark themes](Screenshots/01-Themes.png) and [Processing results](Screenshots/02-Results.png) |

Complete the [IARC questionnaire](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/age-ratings) for the submitted build. Rebind processes books users supply. It includes no ebook catalog, chat, online sharing, ads, or purchases. Use the ratings IARC returns.

## Certification notes

Attach [Sample.epub](Sample.epub) to the certification notes if the form accepts it. Otherwise, provide a public download link after publishing the sample. Test the link while signed out. The sample contains original text created for this test.

### Notes for testers

No account, internet connection, or Calibre installation is needed to clean an EPUB.

1. Save Sample.epub in a new, empty folder under Documents.
2. Launch Rebind from Start. Select Choose books and open Sample.epub. Expect "Your EPUB is ready".
3. Select Show in folder. File Explorer should select Sample (cleaned).epub alongside Sample.epub.
4. Drag Sample (cleaned).epub from File Explorer onto Rebind. Expect "No changes found". The folder should still contain just the two books.

Calibre is optional. Rebind uses it only for DRM-free AZW, AZW3, and MOBI input. Without Calibre, these files produce a message explaining how to proceed.

### Justification for [runFullTrust](https://learn.microsoft.com/windows/apps/package-and-deploy/app-capability-declarations)

Rebind runs as a WPF desktop application under the signed-in user's account. It uses .NET Framework file APIs to read selected books, stage changes, and save corrected EPUBs beside the originals. Show in folder opens File Explorer with the output selected. For optional AZW, AZW3, or MOBI conversion, Rebind launches the user's installed Calibre converter at `%ProgramFiles%\Calibre2\ebook-convert.exe`. Rebind does not request administrator privileges or install background services.
