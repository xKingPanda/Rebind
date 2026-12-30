# First-book test

Can a new reader repair a book, find the saved copy and explain one change without help?

## Prepare one candidate

Record the commit, Windows build, distribution channel and executable SHA-256. Give each of five first-time readers a fresh folder with only [Sample.epub](../store/Sample.epub). Use the same candidate for everyone. Start with Rebind open at the drop screen.

Use the sample instead of a personal book. Do not show the README, a demonstration or a list of controls before the task.

## Give the same prompt to each reader

> This book has a broken sentence and a Japanese reading that appears in the text. Use Rebind to clean it up. Show me where you would find the corrected file later and one change you can see in Rebind.

Let the reader choose the order. If they need help, record where they stopped before offering a hint. Do not count a guided completion as an independent success.

## Score the first attempt

Count a success only if the same reader completes all three steps independently.

| Step | What to observe |
| --- | --- |
| Repair | The folder contains the unchanged sample and a new cleaned EPUB. |
| Locate | The reader identifies the cleaned file in File Explorer. |
| Inspect | The reader opens a comparison and explains the joined sentence or the reading above 東京. |

The release target is **at least four of five** independent completions. Record a missing observation as pending. Stop the test for changed originals, lost text or unexpected output. Investigate a safety failure even if the other four readers succeed.

## Record the outcome

Keep individual notes private. Share the build identifier, count of independent completions, common points of confusion and links to reproducible issues in [issue #2](https://github.com/xKingPanda/Rebind/issues/2). Exclude names, device identifiers, screenshots of personal folders and private text. If the flow changes, repeat the test with new readers.

Automated window tests exercise these controls. Only observed first attempts count toward the reader target.
