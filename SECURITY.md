# Security policy

## Supported version

Security fixes are applied to the latest release and the `main` branch.

## Reporting a vulnerability

Open a GitHub security advisory for this repository when possible. Avoid publishing an exploit, private save, account identifier, token, or other sensitive material in a public issue.

For ordinary compatibility bugs, open an issue containing only:

- the FH6 build number;
- Steam or Microsoft Store/Xbox edition;
- Windows version;
- the redacted application log;
- reproducible steps.

## Expected antivirus detections

The application uses Windows APIs such as `OpenProcess`, `ReadProcessMemory`, `WriteProcessMemory`, `VirtualAllocEx`, and `CreateRemoteThread` to call FH6's own in-memory SQL function. Security products may classify this behavior heuristically. Source availability does not guarantee that an arbitrary precompiled binary matches this repository; prefer official workflow artifacts or build from source and verify release checksums.

## Scope

The application is intended to open only the `ForzaHorizon6` process. It performs no network communication and creates no persistence.
