# SignPath Foundation application preparation

Status: **SignPath Foundation application submitted; approval pending. v0.4.1 is the new icon-enabled release candidate.**

## Public repository

https://github.com/shj2564/SoNG-PC-Remote-Support

## Existing unsigned download/release page

https://github.com/shj2564/SoNG-PC-Remote-Support/releases/tag/v0.4.1

GitHub-hosted v0.4.1 client SHA-256: `a72c68a1dad02c8e5113c26961c4c748635367df057ed71e44e53b8520bda7bc`

## Project summary

SoNG PC Remote Support is a Windows support-request wrapper for user-initiated, consent-based remote support using the open-source RustDesk client. It does not provide unattended access by default, does not configure a permanent remote-access password, and does not automatically approve incoming screen sharing.

## Suggested application form values

- **Project name:** SoNG PC Remote Support
- **Repository URL:** https://github.com/shj2564/SoNG-PC-Remote-Support
- **Download/release page:** https://github.com/shj2564/SoNG-PC-Remote-Support/releases/tag/v0.4.1
- **License:** MIT
- **Maintainer:** GitHub user `shj2564`
- **Artifact to sign:** `SoNGPC.exe` for Windows x64
- **Description:** User-initiated, consent-based Windows remote-support request wrapper for RustDesk. The local user explicitly starts a support request and separately approves the incoming RustDesk screen-sharing session. The wrapper does not configure a permanent unattended-access password, does not automatically approve incoming sessions, and does not silently install itself. If RustDesk receiving is disabled, the wrapper discloses that it may temporarily enable the receiving state for the support session and restores the original setting during cleanup.


Only the project-owned `SoNGPC.exe` wrapper is intended for SignPath Foundation Authenticode signing. RustDesk binaries are third-party upstream artifacts and will not be signed with the SoNG PC project certificate.

## Eligibility checklist

- [x] OSI-approved license: MIT
- [x] Source and build scripts prepared for a public repository
- [x] No proprietary binary included in the signed artifact
- [x] Code signing policy present
- [x] Privacy policy present
- [x] Security policy present
- [x] Team roles documented
- [x] SignPath GitHub Action wiring prepared
- [x] Public GitHub repository created
- [x] GitHub-hosted unsigned release published from a version tag
- [x] SignPath GitHub App installed for the repository (maintainer confirmed)
- [x] SignPath Foundation application submitted (maintainer confirmed)
- [ ] SignPath organization/project/policy identifiers configured
- [ ] First signing request manually approved and verified

## Requested signed artifact

`SoNGPC.exe` for Windows x64.

Expected metadata:

- Product: SoNG PC Remote Support
- File version: release version
- Publisher after approval: SignPath Foundation

## Official application icon

The official application icon is the project-owned **PC + shield + secure connection line** design stored at `assets/SoNGPC-256.png`. The Windows build deterministically produces a multi-resolution ICO (16, 24, 32, 48, 64, 128, 256) and embeds it into `SoNGPC.exe`. The icon is therefore part of the PE artifact covered by the eventual Authenticode signature; changing the icon requires a new build and signing request.

## Release provenance

The release workflow builds on a GitHub-hosted Windows runner, uploads the unsigned `SoNGPC.exe` as a GitHub Actions artifact, and only then submits its artifact ID to SignPath. Production signing remains conditional until the SignPath Foundation application is accepted.
