# Releasing Rebind

Pull requests and pushes to `main` run the [Windows workflow](https://github.com/xKingPanda/Rebind/actions/workflows/windows.yml). It builds the x64 MSIX, extracts it, compares file hashes and runs the window, batch and rejection tests against the packaged executable. The Store submission tests use simulated responses.

## Publish an update

[Rebind 1.4.2](../docs/releases/1.4.2.md) shipped through two builds. GitHub published the portable app with the portable-only marker and skipped the Store job. Microsoft certified the main build separately. See [issue #34](https://github.com/xKingPanda/Rebind/issues/34) for the manual publication and upgrade checks. Do not resubmit this version or use the archived 1.4.1 package.

For a future Store update, follow these steps.

1. Check Partner Center for pending submissions and the live package. Stop if a submission is pending or you cannot identify it. Never publish the [retired 1.4.0 candidates](../docs/releases/1.4.0.md).
2. In a pull request, update both versions in `src/App.cs` to a higher version. Keep the fourth number zero. Run the [manual release checks](../docs/development.md) and record the results in the PR.
3. After review and a passing **Build and test Rebind** check, verify the merged commit on `main`. [Check the artifact](#check-a-release-artifact) from that run.
4. Complete the [first-book test](../docs/first-book.md) for the candidate and check the listing against its supported formats. Automatic submission reuses the live listing. If the listing still promises conversion, update it with the package in Partner Center.
5. [Create a release](https://github.com/xKingPanda/Rebind/releases/new) from the verified commit. Include user-facing changes and leave the assets empty. Publish using the matching tag below.

| Event | GitHub assets | Partner Center |
| --- | --- | --- |
| Pull request, push to main or manual build | Actions artifact for 14 days | No submission |
| Prerelease (`vX.Y.Z-beta.1`) | Portable EXE, checksum and release record | Skipped |
| Stable release (`vX.Y.Z`) | Portable EXE, checksum and release record | Submit for certification and publish after approval |
| Stable release with `<!-- portable-only -->` in the release notes | Portable EXE, checksum and release record | Skipped |

If you submitted the same version in Partner Center, include the exact comment `<!-- portable-only -->` on its own line in the GitHub release notes **before publishing**. Check that the portable files are attached and the Microsoft Store job is skipped. Editing the notes afterward cannot stop a running submission.

Prerelease suffixes are `alpha.N`, `beta.N` or `rc.N` with a positive sequence number. Mark these releases as prereleases on GitHub. A tag must match the compiled version and point to a commit on main. The portable file is unsigned. The MSIX is for Partner Center only.

## Check a release artifact

Download the **Rebind** artifact from the successful Windows run. Expand it into an empty directory. In a clean checkout of that run's commit, use PowerShell 7.4 or later.

```powershell
$run = Read-Host 'Enter the run ID from the GitHub Actions URL'
$digest = Read-Host 'Enter the Rebind.json SHA-256 from the successful build log'
./store/candidate.ps1 -Directory 'C:\RebindArtifact' -Commit (git rev-parse HEAD) -RunId $run -RecordSha256 $digest
```

Take the expected digest from the **Package, extract and test the Windows app** log. The build job passes this digest to both publishing jobs. A retry of a failed job can reuse the successful build. A different build from the same run will fail if its record differs.

The check compares `Rebind.json` with the commit, run, Store identity, version and both file hashes. It also checks the portable checksum and compares the executable inside the MSIX with the portable file. A mismatch stops the check. Keep the record with the release evidence.

The release workflow builds again. Compare hashes within the same run. Separate builds can produce different bytes from the same source. For a manual submission, record the exact MSIX hash before upload and retain its release record.

Run `pwsh -NoProfile -File tests/submission.ps1` to test mismatches and submission responses offline. The reported versions in that test are simulated.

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

The script compiles a private copy of the source, validates the MSIX with MakeAppx, extracts it, compares hashes and tests the extracted executable. A local run without GitHub metadata produces a rehearsal record with no workflow identity. Use the verified unsigned `-Store.msix` from the approved main run for a manual submission. [Microsoft signs the package](https://learn.microsoft.com/windows/msix/package/sign-msix-package-guide) during Store submission. An unsigned local build cannot be installed normally.

## Complete the submission

1. Upload the verified MSIX under **Packages**. Resolve any validation errors before proceeding.
2. Review pricing, markets, and release timing. For a free public release, choose **Free** and public discoverability. Choose manual release after certification if you want to control launch day.
3. Under **Properties**, select the app category and provide support details. Paste the [privacy policy](../docs/privacy.md) into the [privacy text field](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/support-info). Complete the age questionnaire.
4. Check the [English listing, six desktop screenshots and artwork](listing.md) against the candidate. The four panels generated by `screenshots.ps1` belong to an earlier version. Review the publisher name and public contact details.
5. [Export the listing](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/import-and-export-store-listings) before editing. Keep features, keywords and the Windows logo preference together when importing. A partial import cleared those fields during 1.4.2 preparation. Export again and compare the saved fields, image order and captions.
6. Under **Additional Testing Information**, give reviewers the steps and [sample](Sample.epub) location for this version. Under **Submission Options**, check the full-trust explanation against the executable. Review all declarations.
7. Verify **Don't publish this submission until I select Publish now** before submitting for certification. Confirm the hold on the status page. Wait for a separate release decision before selecting **Publish now**.

## Check the live release

1. Confirm the new submission under **Store presence** in Partner Center. Check the public description, release notes and screenshots against the approved listing.
2. Test an in-place update on a PC with the previous Store release. Before updating, record the theme and the hashes of a sample and its cleaned copy. After updating, check that all three are unchanged.
3. Verify the installed version and Store signature. Compare the installed executable with the hash from the build that produced the submitted MSIX.
4. On a clean Windows profile, install from the Store and launch from Start. Drop in a fresh copy of [Sample.epub](Sample.epub). Inspect both examples and check that **Show in folder** selects the cleaned copy. Check that cleaning it again creates no extra file, unsupported inputs stay untouched and the theme persists across launches.

Record the upgrade and clean installation results separately. Note any checks that are still pending.
