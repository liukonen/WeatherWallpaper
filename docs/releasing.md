# Windows release and distribution

The tag workflow currently creates a Store-submission MSIX in a clean `artifacts/msix-stage` directory. It does not include the manifest or generated package assets from that staging directory in a separate ZIP. `MakeAppx` is discovered from the installed Windows SDK rather than pinned to one SDK version.

Set these repository **Actions variables** before creating a release tag:

| Variable | Value |
| --- | --- |
| `MSIX_IDENTITY_NAME` | Exact package identity name assigned by Partner Center. |
| `MSIX_PUBLISHER` | Exact publisher string assigned by Partner Center. |
| `MSIX_PUBLISHER_DISPLAY_NAME` | Publisher name shown to users. |

Tags must be numeric versions such as `v1.2.3` or `1.2.3.4`; the workflow writes the corresponding four-part MSIX version.

## Microsoft Store (current workflow)

SignPath is not used for the current Store-only release workflow. It packages an unsigned MSIX and uploads it as the `WeatherWallpaper-StoreSubmission-*` Actions artifact. Download that package and submit it through Partner Center. Microsoft re-signs Store MSIX/AppX packages after certification. No unsigned MSIX is published as a public GitHub Release.

The separate `installer/build-installer.ps1` utility produces an MSI and is not used by the Store workflow. Its MSI output is unsigned; do not distribute it directly until a trusted MSI signing path is configured.

Use the exact package identity and publisher values from the Store listing. A generic local identity such as `CN=liuko` is not a substitute for the Partner Center identity.

## Future direct downloads

SignPath integration is currently commented out in the release workflow. If direct downloads are added later, restore the SignPath steps and configure these repository **Actions variables**:

- `SIGNPATH_ORGANIZATION_ID`
- `SIGNPATH_PROJECT_SLUG`
- `SIGNPATH_SIGNING_POLICY_SLUG`

Add `SIGNPATH_API_TOKEN` as a repository **Actions secret**. In SignPath, configure GitHub.com as the trusted build system, link the project/repository, and configure the artifact configuration for the uploaded ZIP-wrapped MSIX artifact. Require manual approval for each signing request. Set `MSIX_PUBLISHER` to the exact subject of the issued certificate.

Before applying to SignPath Foundation, publish a complete [Code signing policy](CODE_SIGNING_POLICY.md), including actual maintainer/reviewer/approver roles and names. Do not publish the template with its TODOs unresolved.

## CI

Pull requests and branch pushes build and test the solution, collect coverage, and run `MakeAppx` against the package manifest. Tag releases run the tests again before producing a package.
