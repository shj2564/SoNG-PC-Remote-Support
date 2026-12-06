# Code signing policy

Free code signing provided by SignPath.io, certificate by SignPath Foundation.

## Current status

SoNG PC Remote Support is preparing an application to the SignPath Foundation open-source code-signing program. **No release should be described as SignPath-signed until the application is accepted and an Authenticode signature has been independently verified.**

Until then, the release workflow publishes the Windows client unsigned with SHA-256 checksums.

## Signed artifact

Only the following project-owned artifact is eligible for SignPath signing:

- `SoNGPC.exe` — Windows x64 end-user support request client, built entirely from source and build scripts in this repository.

The administrator executable, server code, web files, and any RustDesk executable are not submitted for signing under this policy.

## Build origin

Production signing requests must originate from the version-controlled GitHub Actions release workflow in this repository and must be built on GitHub-hosted runners. The unsigned artifact is first uploaded to GitHub Actions and is then referenced by its GitHub artifact ID when submitted to SignPath.

Each production signing request requires manual approval in SignPath.

## Team roles

- Authors / committers: [@shj2564](https://github.com/shj2564)
- Reviewers: [@shj2564](https://github.com/shj2564)
- Signing approver: [@shj2564](https://github.com/shj2564)

For a single-maintainer project these roles are currently held by the same maintainer. Contributions from other people are reviewed before merge.

## Artifact restrictions

The SignPath artifact configuration should enforce:

- file name: `SoNGPC.exe`
- product name: `SoNG PC Remote Support`
- file/product version: the version declared by the tagged release
- Windows PE Authenticode signing only

Third-party binaries, including RustDesk, must not be signed with the SoNG PC project certificate.

## Verification

After signing, the release workflow must verify the Authenticode signature before publishing the artifact. Users can also verify a downloaded file with:

```powershell
Get-AuthenticodeSignature .\SoNGPC.exe | Format-List Status,SignerCertificate,TimeStamperCertificate,Path
Get-FileHash .\SoNGPC.exe -Algorithm SHA256
```

A signed production release is expected to report a valid Authenticode signature with SignPath Foundation as publisher and a timestamp.

## Privacy

See [PRIVACY.md](PRIVACY.md).

SoNG PC does not silently enable unattended access. A support session is initiated by the local user and the incoming RustDesk session requires separate visible approval.
