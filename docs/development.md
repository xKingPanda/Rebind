# Building Rebind

For Microsoft Store packaging, follow the [Store submission guide](../store/README.md).

## Windows tests

[GitHub Actions](https://github.com/xKingPanda/Rebind/actions/workflows/windows.yml) builds and tests Rebind on every pull request and push to main. To reproduce the run, use PowerShell 7 in a fresh checkout on 64-bit Windows. The .NET Framework compiler writes Rebind.exe to the project folder.

```powershell
.\src\build.cmd
Copy-Item -LiteralPath .\store\Sample.epub -Destination .\tests\Sample.epub -ErrorAction Stop
pwsh -NoProfile -STA -File .\tests\window.ps1
pwsh -NoProfile -STA -File .\tests\rejections.ps1
pwsh -NoProfile -STA -File .\tests\portable.ps1
```

The portable test uses a WPF application in a fresh process for each launch. It checks a folder move, independent settings, an unrelated working directory and a read-only settings file. Use a short temporary path without `#` if the .NET Framework test executable cannot load its assemblies. Before release, also try a read-only app directory with a writable book folder and verify theme persistence in the installed Store package.

Look for `PASS reviewer sample` in the window test log. This confirms the public sample gained furigana, the original stayed intact and a second pass produced no extra copy. A missing sample fails the staging step on GitHub.

Look for `PASS existing cleaned copies preserved` to verify that cleaning the original beside two edited copies creates `Sample (cleaned) 3.epub`. The test compares all three earlier file hashes, checks the new book's furigana and the **Show in folder** target, and checks for leftover files.

### Check saved examples

Run `tests/window.ps1` with the staged sample. The test renders WPF controls offscreen, sends file-drop events and routes keyboard events through the window. It checks both themes, narrow windows, long names, mixed batches, retry and clearing the last book's excerpts. It checks the File Explorer target without launching Explorer.

The example list keeps the first available excerpt for each of three categories. It limits each side to 180 UTF-16 code units and skips unsupported markup. A book with only style repairs can have a saved copy without an example. The window test covers English and Japanese EPUBs, HTML and FB2.

To refresh the README screenshots, use the fresh folder printed by the window test. Copy `home.png`, `dark.png`, `english-light.png`, `furigana-dark.png`, `batch.png`, `unchanged.png` and `failed.png` to `docs`. Copy `sample-light.png` as `docs/done.png`.

For the Store, check the [six desktop screenshots and captions](../store/listing.md) against the candidate. The four panels from `store/screenshots.ps1` show an older version. Use only the public sample and invented files.

Before release, check real keyboard focus and File Explorer selection on an installed build. Run the [first-book test](first-book.md) separately.

### Check the build and input formats

The build lists reusable source files in `src/core.rsp` and application-specific files in `src/build.cmd`. Keep both lists explicit. Run the build from a clean checkout.

`BookCore.cs` handles format selection, archive safety checks and output naming. `WindowCore.cs` handles startup, file selection, drag and drop, and themes. The EPUB pipeline and window layout live in `Book.cs` and `Ui.cs`. The FB2 suite also checks that a folder occupying the first output name is preserved and the next filename is used.

Look for `PASS FB2` in the window test log. The test drops a UTF-16 FictionBook, checks the cleaned XML against the expected book, then exercises a mixed batch. FB2 cleanup skips poems, code, metadata and embedded images. It never inserts HTML ruby elements.

Look for `PASS HTML` to verify standalone HTML, HTM and XHTML. These tests compare complete output bytes, including markup, scripts and comments. The cleaner supports a conservative subset of UTF-8 pages with explicit closing tags for non-void elements.

The window test also creates EPUBs with English and Japanese paragraphs. It checks spacing, line breaks, ruby, image bytes, repeated cleanup and theme changes. It simulates file drops and startup arguments, including duplicates and a damaged book between valid files. The rejection tests cover malformed, encrypted and signed files.

The window suite runs `tests/lines.ps1` on EPUB, HTML and XHTML. It checks consecutive breaks, indentation, list and verse layout, nonempty breaks and the comparison for a sentence with emphasis. The startup test passes different spellings of one path and verifies that a separate book with the same name still gets its own copy.

Run private library checks locally. For a release, also [test the installed Store app](../store/README.md#check-the-live-release) to verify Start menu activation, File Explorer selection and theme persistence across launches.

To start a batch from PowerShell, pass each book as a separate argument.

```powershell
.\Rebind.exe 'C:\Books\First book.epub' 'C:\Books\Second book.epub'
```

## Windows installation checks

On a disposable GitHub-hosted Windows runner, the Store build tests a separately signed copy. The test installs the package and checks the executable. It opens the sample, switches themes, visits both comparison pages and finds **Show in folder**. With a desktop shell it also checks that File Explorer selects the cleaned copy. A warning means the runner had no desktop shell and selection still needs a desktop check.

The test launches the installed app again with the saved copy, checks that the theme persisted and confirms that no third book appeared. It removes its installation and temporary certificates. The build verifies that the unsigned upload package stayed unchanged. This check runs only on hosted runners.

To exercise portable preferences with a directory that actually blocks new files, run `pwsh -NoProfile -File tests/portable.ps1 -CheckDirectory` after building and staging the sample. The test changes permissions only on its own temporary directory and checks that the write probe fails. Windows CI runs this test automatically.

## Local library checks

```powershell
.\tests\library.ps1 -Folder 'C:\Books'
```

The library check uses temporary copies of EPUB files. It skips filenames containing `(cleaned)`.

Each row reports HTML files, reading fixes and spacing fixes. The test checks original file hashes, resources, references and text apart from whitespace and reading delimiters. It runs cleanup again to catch repeated edits.

## Japanese readings

Run `pwsh -NoProfile -STA -File tests/check.ps1` after building. The test creates its own EPUBs.

- `PASS Japanese notes and explicit furigana` checks that `予定（たぶん）` and ASCII parentheses stay in the sentence. Rebind formats explicit readings such as `山《やま》` and `｜東京《とうきょう》`. This rule leaves genuine readings written in parentheses as ordinary text, too.
- `PASS unrelated anchors leave plain prose intact` checks that repeated reading markers in one chapter cannot turn plain headings and bold text elsewhere into ruby. The test also verifies recovery of the marked readings.
