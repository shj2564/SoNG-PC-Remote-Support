# Security policy

## Supported versions

The latest tagged release is supported. Older development snapshots may be retained for historical reference but are not security-supported.

## Reporting a vulnerability

Please use GitHub's private Security Advisory reporting for vulnerabilities whenever possible. Do not publish credentials, access tokens, private keys, endpoint secrets, or sensitive host information in a public issue.

## Security design constraints

SoNG PC is designed around explicit user consent:

- no automatic acceptance of incoming screen sharing;
- no permanent unattended-access password configuration;
- no silent installation or startup registration;
- no broad termination of unrelated RustDesk processes;
- no secrets committed to the repository.

Release automation must fail closed when required signing or build-verification checks fail.
