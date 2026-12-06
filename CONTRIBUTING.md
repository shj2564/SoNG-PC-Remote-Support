# Contributing

Contributions are welcome through GitHub pull requests.

Changes that affect authentication, consent, remote-session lifecycle, build scripts, release workflows, code-signing configuration, or update/download behavior require careful review because they are security-sensitive.

Do not commit:

- private keys or certificate files;
- GitHub, SignPath, broker, or administrator tokens;
- production secrets or passwords;
- generated signed binaries.

All production release artifacts must be built from the committed source by the release workflow.
