# SignPath Foundation application preparation

Status: **repository preparation complete; application not yet submitted**.

## Intended public repository

https://github.com/shj2564/SoNG-PC-Remote-Support

## Project summary

SoNG PC Remote Support is a Windows support-request wrapper for user-initiated, consent-based remote support using the open-source RustDesk client. It does not provide unattended access by default, does not configure a permanent remote-access password, and does not automatically approve incoming screen sharing.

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
- [ ] Public GitHub repository created
- [ ] GitHub-hosted unsigned release published from a version tag
- [ ] SignPath GitHub App installed for the repository
- [ ] SignPath Foundation application submitted
- [ ] SignPath organization/project/policy identifiers configured
- [ ] First signing request manually approved and verified

## Requested signed artifact

`SoNGPC.exe` for Windows x64.

Expected metadata:

- Product: SoNG PC Remote Support
- File version: release version
- Publisher after approval: SignPath Foundation

## Release provenance

The release workflow builds on a GitHub-hosted Windows runner, uploads the unsigned `SoNGPC.exe` as a GitHub Actions artifact, and only then submits its artifact ID to SignPath. Production signing remains conditional until the SignPath Foundation application is accepted.
