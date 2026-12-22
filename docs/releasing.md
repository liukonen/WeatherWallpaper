# Windows release and distribution

The tag workflow creates a Store-submission MSIX in a temporary staging directory. Release and pull-request builds share `installer/MSIX/Build-Msix.ps1`, so manifest updates and SDK discovery stay in one place.

Set these repository **Actions variables** before creating a release tag:

| Variable | Value |
| --- | --- |
| `MSIX_IDENTITY_NAME` | Exact package identity name assigned by Partner Center. |
| `MSIX_PUBLISHER` | Exact publisher string assigned by Partner Center. |
| `MSIX_PUBLISHER_DISPLAY_NAME` | Publisher name shown to users. |

Tags must be numeric versions such as `v1.2.3` or `1.2.3.4`; the workflow writes the corresponding four-part MSIX version.
The application assembly and default installer version are 2.0.0 (displayed as 2.0 in About).

## Microsoft Store (current workflow)

SignPath is not used for the current Store-only release workflow. It packages an unsigned MSIX and uploads it as the `WeatherWallpaper-StoreSubmission-*` Actions artifact. Download that package and submit it through Partner Center. Microsoft re-signs Store MSIX/AppX packages after certification. No unsigned MSIX is published as a public GitHub Release.

The separate `installer/build-installer.ps1` utility produces an MSI and is not used by the Store workflow. Its MSI output is unsigned; do not distribute it directly until a trusted MSI signing path is configured.
The MSI uses WiX's feature tree; select the optional “Start WeatherWallpaper with Windows” feature to add a Startup-folder shortcut. It is not selected by default. With WiX Toolset 5, install the matching UI extension using `wix extension add WixToolset.UI.wixext/5.0.0` before building.
The Store MSIX registers a Windows startup task disabled by default. Users can enable or disable it in Windows Startup Apps; the package does not create a direct Startup-folder shortcut.

Use the exact package identity and publisher values from the Store listing. A generic local identity such as `CN=liuko` is not a substitute for the Partner Center identity.

## Future direct downloads

SignPath integration is currently commented out in the release workflow. If direct downloads are added later, restore the SignPath steps and configure these repository **Actions variables**:

- `SIGNPATH_ORGANIZATION_ID`
- `SIGNPATH_PROJECT_SLUG`
- `SIGNPATH_SIGNING_POLICY_SLUG`

Add `SIGNPATH_API_TOKEN` as a repository **Actions secret**. In SignPath, configure GitHub.com as the trusted build system, link the project/repository, and configure the artifact configuration for the uploaded ZIP-wrapped MSIX artifact. Require manual approval for each signing request. Set `MSIX_PUBLISHER` to the exact subject of the issued certificate.

If direct distribution is enabled later, publish a complete Code signing policy with the real maintainer/reviewer/approver roles before applying to SignPath Foundation.

## CI

Pull requests and branch pushes build and test the solution, collect coverage, and run `MakeAppx` against the package manifest. Tag releases run the tests again before producing a package.
