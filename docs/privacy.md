# Rebind privacy policy

Rebind processes ebooks on your computer. It does not send your books, file names, or usage data to the developer. It has no account system, analytics, advertising, or automatic crash reporting.

## Files on your computer

Rebind reads the books you open, including any personal information in their text, metadata, or file paths. It shows file names and processing results in the window. It does not keep a history of your books.

Rebind writes a temporary file beside each original. When it saves a cleaned EPUB, it renames that file and leaves the original intact. It tries to remove temporary files after processing. An interruption can leave temporary files behind. You can delete the cleaned copies and leftover temporary files in File Explorer.

If you use a shared or synced folder, its sharing and sync settings also apply to the files Rebind creates there.

Rebind saves your light or dark theme in `Rebind\theme.txt` under local app data. Delete that file while Rebind is closed to reset the preference.

## Other programs

For AZW, AZW3, and MOBI files, Rebind passes the book path and a temporary output path to your local installation of Calibre. Calibre reads the book and writes an EPUB in the Windows temporary folder. Rebind tries to delete that EPUB after processing. EPUB input skips Calibre entirely.

When you select **Show in folder**, Rebind passes the saved file path to Windows File Explorer.

## Questions

You can ask about privacy on the [Rebind issue tracker](https://github.com/xKingPanda/Rebind/issues). Issues are public. Leave out personal information, file paths, and book contents.
