# SoNG PC Remote Support

<p align="center"><img src="assets/SoNGPC-256.png" width="160" alt="SoNG PC Remote Support icon"></p>

SoNG PC Remote Support is a small Windows support-request wrapper around the open-source RustDesk remote desktop client. It is designed for **user-initiated, consent-based support**: the user starts SoNG PC, approves the support request, and separately approves the incoming RustDesk screen-sharing session.

> This repository does not contain RustDesk binaries, passwords, private keys, administrator tokens, or unattended-access credentials.

## Security and consent model

- The user explicitly starts the support request.
- Screen sharing still requires RustDesk's visible incoming-session approval.
- SoNG PC does not configure a permanent unattended-access password.
- SoNG PC does not install itself or register automatic startup.
- Existing user-started RustDesk processes are preserved.
- The public client can reuse an already-online RustDesk receiver; otherwise it temporarily prepares a receiver and restores the user's `stop-service` setting when the support session ends.
- Before a support request is submitted, the local consent dialog discloses that the RustDesk receiving state may be temporarily enabled and restored at session end.
- Administrator and client lifecycle events are correlated using a hashed request identifier; passwords and screen contents are not written to SoNG PC diagnostics.

This project is intended only for support sessions requested and approved by the person using the target computer.

## Official application icon

The official SoNG PC icon is the selected **PC + shield + secure connection line** design. The committed 256×256 PNG is deterministically converted during each Windows build into a multi-resolution ICO containing 16, 24, 32, 48, 64, 128, and 256 pixel images, then embedded in both Windows executables.

## Components

| Component | Purpose |
| --- | --- |
| `windows/SoNGPC.exe` | End-user support request client. This is the public Windows artifact intended for Authenticode signing. |
| `windows/SoNGPC-Admin.exe` | Administrator-side request console. It is not part of the public signed release. |
| `server/server.py` | Lightweight request broker. |
| `web/` | Support download page and local administrator page. |

## Build

Requirements: Windows x64 with .NET Framework 4.x C# compiler and Python 3.12+.

```powershell
powershell -ExecutionPolicy Bypass -File .\windows\build.ps1
python .\test_lifecycle.py
python .\test_integration.py
powershell -ExecutionPolicy Bypass -File .\test_hidden.ps1 -Root .
```

The public client is produced at `windows\dist\SoNGPC.exe`.

## Releases

Tags matching `v*` are built on a GitHub-hosted Windows runner. The release workflow uploads the unsigned build as a GitHub Actions artifact before any optional SignPath signing request. Until the SignPath Foundation application is approved and configured, releases are published as **unsigned** and include SHA-256 checksums.

After SignPath is configured, the workflow submits only `SoNGPC.exe` for Authenticode signing and verifies the resulting Windows signature before publishing it.

## Code signing policy

See [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md).

**Free code signing provided by SignPath.io, certificate by SignPath Foundation.**

The public repository and first GitHub-hosted unsigned release (`v0.3.7`) are available. The project has not yet been accepted into the SignPath Foundation program, so current Windows release files remain unsigned.

## Privacy

See [PRIVACY.md](PRIVACY.md). SoNG PC contacts only the support infrastructure and third-party download source necessary to perform a support session initiated by the user.

## Third-party software

SoNG PC interoperates with RustDesk but does not redistribute or sign RustDesk binaries. RustDesk is an independent open-source project licensed under AGPL-3.0. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## License

SoNG PC Remote Support source code is licensed under the [MIT License](LICENSE).
