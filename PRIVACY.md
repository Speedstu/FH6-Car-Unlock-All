# Privacy

FH6 Car Unlock All is designed to operate locally and with minimal data exposure.

## Application behavior

The application does not:

- connect to the internet;
- send telemetry or crash reports;
- collect account information;
- read browser profiles, cookies, passwords, tokens, or clipboard contents;
- install a service, scheduled task, startup entry, driver, or updater;
- write its activity log to disk.

The application enumerates running processes to locate `ForzaHorizon6`, opens that process, reads its main module to find the in-memory database function, and executes a fixed set of SQL statements inside FH6.

The UI log remains in memory. It is placed on the clipboard only when the user explicitly clicks **Copy log**.

## Build-time network access

The optional local build script can download:

- Microsoft's official `dotnet-install.ps1` script and .NET SDK;
- packages from the official NuGet v3 endpoint.

Build tools and caches are stored under the project directory and are excluded from Git.

## Sharing diagnostics

Before posting logs publicly, review them. The current log avoids filesystem paths and memory addresses, but it can contain a temporary process ID and error messages from Windows or FH6.
