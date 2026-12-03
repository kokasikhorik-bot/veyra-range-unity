# GitHub Actions build

Workflow: `.github/workflows/build-ios.yml`.

1. `check-license` verifies that the encrypted Unity Actions secrets exist without printing their contents.
2. `unity-ios` uses the official Unity editor through GameCI to export the Xcode project on Ubuntu.
3. `unsigned-ipa` downloads that project on `macos-15-intel`, builds with Xcode and signing disabled, and packages the compiled device app in `Payload/*.app`.
4. In parallel, `unity-video` builds the Linux player and records a deterministic 26-second Unity demo under Xvfb. It encodes the screenshots to MP4 and validates decoding.
5. Only after both builds succeed, `release` uploads the unsigned IPA, MP4 and poster to a GitHub Release and prints direct download URLs.

Start **Actions → Unity iPhone IPA and gameplay video → Run workflow**. The default release tag is `prototype-0.1.0`. A pushed `v*` tag also triggers the build. Actions is never triggered from an untrusted pull request. Third-party actions are pinned to commit SHAs.

## Unity credentials

Unity activation is required on GitHub runners too. GameCI's documented Personal flow uses these repository Actions secrets:

- `UNITY_EMAIL`
- `UNITY_PASSWORD`
- `UNITY_LICENSE`: contents of the `.ulf` file created by activating the account in Unity Hub.

The GitHub token is used to push/dispatch from the task. The workflow itself uses the automatically provided `GITHUB_TOKEN` only for publishing releases; it does not embed a personal token. Credentials and license contents must never be committed.

If activation is missing, the first job reports the missing secret and stops without scheduling the large Unity and Xcode jobs. A workflow file alone is not evidence that a player or IPA has been built. See the actual Actions run and uploaded artifacts.

## Download links

After success, the Release assets have direct binary-download URLs, such as the paths returned in the release job's summary. IPA files belong in Release assets, not a Git source tree. Public source files use GitHub's raw endpoint. Do not treat either kind of URL as existing until its file has been uploaded.

Unsigned IPAs require valid signing before installation on an ordinary iPhone. No signing certificate or provisioning profile is required for this unsigned packaging workflow.
