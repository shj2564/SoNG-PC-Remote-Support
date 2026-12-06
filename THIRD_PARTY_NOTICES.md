# Third-party notices

## RustDesk

SoNG PC Remote Support interoperates with the RustDesk remote desktop client.

- Project: https://github.com/rustdesk/rustdesk
- License: GNU Affero General Public License v3.0 (AGPL-3.0)
- Project documentation: https://rustdesk.com/docs/

RustDesk is not authored by this project. The SoNG PC repository does not contain a RustDesk binary and the SignPath signing policy must not sign a RustDesk executable with the SoNG PC project certificate.

When a RustDesk executable is obtained at runtime, it remains an upstream RustDesk artifact governed by RustDesk's own license and release process.

## GitHub Actions

Release automation uses official GitHub Actions and, after approval/configuration, SignPath's official GitHub signing-request action. Their respective repositories and licenses govern those workflow components.
