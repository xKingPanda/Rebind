# Rebind privacy policy

Rebind processes ebooks on your computer. It does not send your books, file names, or usage data to the developer. It has no account system, analytics, advertising, or automatic crash reporting.

## Files on your computer

Rebind reads the books you open, including any personal information in their text, metadata, or file paths. It shows file names and processing results in the window. It does not keep a history of your books.

Rebind writes a temporary file beside each original. When it saves a cleaned copy, it renames that file and leaves the original intact. It tries to remove temporary files after processing. An interruption can leave temporary files behind. You can delete the cleaned copies and leftover temporary files in File Explorer.

If you use a shared or synced folder, its sharing and sync settings also apply to the files Rebind creates there.

The Microsoft Store app and earlier portable versions save your theme in `Rebind\theme.txt` under local app data. The development portable build leaves that setting untouched. It reads only `Rebind.theme.txt` beside the executable and creates it only when you change the theme. Without that file, it starts in light mode. In a read-only folder, changes apply to the current session only. Close Rebind before moving the theme file with the executable or deleting the relevant settings file to reset the theme.

## Other programs

For AZW, AZW3, and MOBI files, Rebind passes the book path and a temporary output path to your separate installation of Calibre. Calibre writes an intermediate `Rebind-<unique ID>.epub` beside the book in the development portable build, or in the Windows temporary folder for the Store app and older portable versions. Rebind tries to delete it after success or failure. Windows and Calibre can create and manage other files independently. EPUB input skips Calibre entirely.

When you select **Show in folder**, Rebind passes the saved file path to Windows File Explorer.

## Questions

You can ask about privacy on the [Rebind issue tracker](https://github.com/xKingPanda/Rebind/issues). Issues are public. Leave out personal information, file paths, and book contents.
