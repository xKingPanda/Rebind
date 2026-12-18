# Submit Rebind to the Microsoft Store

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

Install from the Store on a clean Windows profile. Launch from Start, drop in Sample.epub, and check **Show in folder**. Confirm that the original remains and that the cleaned copy needs no further edits. Test the optional Calibre integration separately. Check theme persistence after closing and reopening the app.

Once the listing is live, verify the public link from Product identity while signed out. Put that link first in the GitHub README and label the standalone EXE as an unsigned portable alternative. Store signing covers only the Store distribution.

For updates, increase the version in `src/App.cs` and keep the fourth component zero. Reuse the same product identity.
