# Rebind privacy policy

Rebind processes ebooks on your computer. It does not send your books, file names, or usage data to the developer. It has no account system, analytics, advertising, or automatic crash reporting.

## Files on your computer

Rebind reads the books you open, including any personal information in their text, metadata, or file paths. It shows file names and processing results in the window. Version 1.4.2 holds up to three short examples per saved book in memory. Starting another cleanup replaces the results. Rebind does not write a separate excerpt file or keep a book history.

Rebind writes a temporary file beside each original. When it saves a cleaned copy, it renames that file and leaves the original intact. It tries to remove temporary files after processing. An interruption can leave temporary files behind. You can delete the cleaned copies and leftover temporary files in File Explorer.

If you use a shared or synced folder, its sharing and sync settings also apply to the files Rebind creates there.

The Microsoft Store app and earlier portable versions save your theme in `Rebind\theme.txt` under local app data. Portable 1.4.2 leaves that setting untouched. It reads only `Rebind.theme.txt` beside the executable and creates it only when you change the theme. Without that file, it starts in light mode. In a read-only folder, changes apply to the current session only. Close Rebind before moving the theme file with the executable or deleting the relevant settings file to reset the theme.

## Other programs

This build processes supported files directly. It does not launch a converter or send books to a device. Older builds may invoke Calibre for Kindle formats.

When you select **Show in folder**, Rebind passes the saved file path to Windows File Explorer. Version 1.4.2 checks open Explorer windows to find the folder and selects the saved file if nothing is selected.

## Questions

You can ask about privacy on the [Rebind issue tracker](https://github.com/xKingPanda/Rebind/issues). Issues are public. Leave out personal information, file paths, and book contents.
