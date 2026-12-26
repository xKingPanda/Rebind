# Releasing Rebind

Pull requests and pushes to `main` run the [Windows workflow](https://github.com/xKingPanda/Rebind/actions/workflows/windows.yml). It builds the x64 MSIX, extracts it, compares file hashes and runs the window, batch and rejection tests against the packaged executable. The Store submission tests use simulated responses.

## Publish an update

1. In a pull request, update both versions in `src/App.cs` to a higher version. Keep the fourth number zero. Run the [manual release checks](../docs/development.md) and record the results in the PR.
2. Merge after **Build and test Rebind** passes. Confirm the same check on `main`.
3. [Create a release](https://github.com/xKingPanda/Rebind/releases/new) from that commit. Include user-facing changes and leave the assets empty. Publish using the matching tag below.

| Event | GitHub assets | Partner Center |
| --- | --- | --- |
| Pull request, push to main or manual build | Actions artifact for 14 days | No submission |
| Prerelease such as `v1.4.0-beta.1` | Portable EXE and SHA-256 checksum | Skipped |
| Stable release such as `v1.4.0` | Portable EXE and SHA-256 checksum | Submit for certification and publish after approval |
| Stable release with `<!-- portable-only -->` in the release notes | Portable EXE and SHA-256 checksum | Skipped |

If you submitted the same version in Partner Center, include the exact comment `<!-- portable-only -->` on its own line in the GitHub release notes **before publishing**. Check that the portable files are attached and the Microsoft Store job is skipped. Editing the notes afterward cannot stop a running submission.

Prerelease suffixes are `alpha.N`, `beta.N` or `rc.N` with a positive sequence number. Mark these releases as prereleases on GitHub. A tag must match the compiled version and point to a commit on main. The portable file is unsigned. The MSIX is for Partner Center only.

The [1.4.0 checklist](../docs/releases/1.4.0.md) covers the release notes and the choice between automated submission with the existing listing and a manual listing update.

## Configure Store access

Follow [Microsoft’s submission API setup](https://learn.microsoft.com/windows/uwp/monetize/create-and-manage-submissions-using-windows-store-services) to associate a Microsoft Entra tenant with Partner Center and authorize a dedicated application with the Manager role. Review the scope of that role before granting access.

In [GitHub Environments](https://github.com/xKingPanda/Rebind/settings/environments), limit `microsoft-store` to branch `main` and tags `v*.*.*`. Add environment secrets `STORE_TENANT_ID`, `STORE_CLIENT_ID` and `STORE_CLIENT_SECRET` (the key value). Rotate the key before expiration. Run **Windows CI and release** manually from main with **Check Partner Center access** selected. Confirm the published version in the Microsoft Store job. This check reads the existing submission without creating a draft.

## Troubleshooting

The workflow supports a single published x64 package. It copies the published listing, replaces the package and requests immediate publication after certification. Existing submissions block automation. A successful commit starts Microsoft processing. Check certification and availability in Partner Center.

If the upload fails, inspect the submission ID in the job log. Resolve API-created drafts through the [submission API](https://learn.microsoft.com/windows/uwp/monetize/manage-app-submissions) before retrying. If only credentials were missing, fix them and **re-run failed jobs** so the original artifact is reused. A full rerun will stop at existing release assets to prevent overwrites.

## Manual packaging and first submission

## Open the reserved product

In [Partner Center](https://partner.microsoft.com/dashboard), select **Apps and games** and then **Rebind** under **DemonTech**. The [product identity](https://learn.microsoft.com/windows/apps/publish/view-app-identity-details) is already in [AppxManifest.xml](AppxManifest.xml). The Store ID is `9MZ84BWPNXCL`.

In **Application overview**, find **Product release** and select **Start submission** or reopen the existing draft. Under [Submission options](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/manage-submission-options), choose the hold for manual publishing and save it. The default allows automatic publication after certification.

## Prepare the package

The build runs on x64 Windows with PowerShell 7.4 or later. The local workspace already has MakeAppx. On another machine, use the x64 [Windows SDK MakeAppx tool](https://learn.microsoft.com/windows/msix/package/create-app-package-with-makeappx-tool) with `-MakeAppx`, or extract [Microsoft.Windows.SDK.BuildTools 10.0.26100.9457](https://www.nuget.org/packages/Microsoft.Windows.SDK.BuildTools/10.0.26100.9457) to `bin\sdk`.

Run `.\store\build.ps1` from the repository root for a rehearsal. The preview has a test identity. Never upload it or offer it as a download.

Build the reserved product from the repository root with `.\store\build.ps1 -Store`.

The script compiles a private copy of the source, validates the MSIX with MakeAppx, extracts it, compares hashes, and runs the window and rejection tests against the extracted executable. Use only the `-Store.msix` path printed after **Verified**. [Microsoft signs the package](https://learn.microsoft.com/windows/msix/package/sign-msix-package-guide) during Store submission. An unsigned local build cannot be installed normally.

## Complete the submission

1. Upload the verified MSIX under **Packages**. Resolve any validation errors before proceeding.
2. Review pricing, markets, and release timing. For a free public release, choose **Free** and public discoverability. Choose manual release after certification if you want to control launch day.
3. Under **Properties**, select the app category and provide support details. Paste the [privacy policy](../docs/privacy.md) into the [privacy text field](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/support-info). Complete the age questionnaire.
4. Use the [English listing](listing.md), [app tile](Screenshots/AppTile.png), and both desktop screenshots in [Screenshots](Screenshots/). Review the publisher name and any public contact details before submitting.
5. Use the test instructions and full-trust explanation in [listing.md](listing.md). Supply [Sample.epub](Sample.epub) to the reviewers. Confirm the attachment or download works before you submit.
6. After the release review, confirm the manual hold, review all declarations, and submit for certification. A successful local build cannot guarantee approval.

## Check the live release

Install from the Store on a clean Windows profile. Launch from Start, drop in Sample.epub, and check **Show in folder**. Confirm that the original remains and that the cleaned copy needs no further edits. Check that unsupported formats leave the source untouched. Check theme persistence after closing and reopening the app.

For updates, increase the version in `src/App.cs` and keep the fourth component zero. Reuse the same product identity.
