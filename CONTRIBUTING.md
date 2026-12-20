# Contributing to Rebind

## Issues
Search existing issues before opening a new one: https://github.com/xKingPanda/Rebind/issues

Use the bug report or feature request template. For a bug, include your Rebind and Windows versions, reproduction steps, and expected and actual behavior.

For EPUB problems, share a minimal sample only if you have permission. Do not include private files.

## Pull requests
For larger changes, consider opening an issue to discuss the approach. Keep each pull request focused, link the relevant issue if there is one, and complete the pull request template with test results.

For Windows build and local test instructions, see:
https://github.com/xKingPanda/Rebind/blob/main/docs/development.md

GitHub Actions builds and tests Rebind on pull requests and pushes to main. When changing cleanup behavior, add a regression test where practical and check that original books and earlier cleaned copies are preserved.
