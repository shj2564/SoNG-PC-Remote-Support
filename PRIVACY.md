# Privacy policy

## Scope

This policy covers the SoNG PC Remote Support wrapper, request broker, and project-operated support web page. RustDesk is a separate open-source project with its own project documentation and policies.

## Network activity

SoNG PC performs network communication only in connection with a support session initiated by the user.

The client may communicate with:

- `song119.kro.kr` to download the SoNG PC client and exchange short-lived support-request state.
- the configured RustDesk rendezvous/relay infrastructure to determine receiver availability and, after the user separately approves an incoming session, carry the remote-support connection.
- the official RustDesk distribution source when SoNG PC needs an upstream RustDesk portable executable and no suitable local copy is available.

## Data handled by the SoNG PC broker

A support request can contain:

- the RustDesk numeric endpoint ID needed to route the requested support session;
- a random request identifier and request secret used only for that request;
- request lifecycle state such as pending, claimed, connected, finished, failed, or cancelled;
- normal web-server connection metadata such as source IP address in infrastructure logs.

The broker does not ask the user to submit a Windows password, RustDesk permanent password, clipboard content, files, or screen contents.

Request state is transient and maintained for request/session timeouts. Minimal operational diagnostics may contain a truncated hash of a random request identifier so events can be correlated without writing the raw request identifier.

## Remote desktop traffic

Screen, input, clipboard, audio, and file-transfer behavior (when enabled and approved) is handled by RustDesk, not by the SoNG PC broker. The SoNG PC wrapper does not record remote desktop screen contents.

## Local configuration

If RustDesk is locally configured with `stop-service = 'Y'`, SoNG PC may temporarily change that one setting for the user-requested support session and restore the original value during cleanup. Other RustDesk configuration changes are preserved.

SoNG PC does not install itself, configure automatic startup, or set a permanent unattended-access password.

## User choice

Starting SoNG PC requests support. Closing/cancelling the request cancels the broker request. An incoming RustDesk screen-sharing connection still requires separate visible approval by the target user.

## Contact

Security and privacy issues may be reported through the repository's GitHub Security Advisory feature or issue tracker when no sensitive information is involved.
