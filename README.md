# FH6 Car Unlock All

A small, open-source Windows utility that queues **only the cars missing from your FH6 garage**. Cars already owned or already queued are skipped.

> [!WARNING]
> Use this tool **offline only** and back up your FH6 save first. Save modification always carries risk. This project is unofficial and is not affiliated with Microsoft, Xbox, Playground Games, or Turn 10.

## What it does

1. Detects `ForzaHorizon6.exe`.
2. Opens only that process with the memory rights required for SQL execution.
3. Resolves FH6's in-memory `CDatabase`.
4. Creates one-time backup tables for `Profile0_FreeCars` and `ContentOffersMapping`.
5. Skips every `CarId` already present in `Profile0_Career_Garage`.
6. Skips grants already queued in `Profile0_FreeCars`.
7. Queues the remaining cars through FH6's free-car path, allowing the game to create valid garage instances itself.

The selection comes directly from `Data_Car`, not only from the Autoshow. Special ID `3300` is excluded. DLC licensing and game-side restrictions can still apply, and internal or unreleased database entries may not behave like normal player-owned cars.

## Privacy and OPSEC

The application:

- makes no network requests;
- has no telemetry, updater, account login, or persistence mechanism;
- does not read browser data, credentials, tokens, or save files;
- keeps its UI log in memory only unless the user manually copies it;
- targets only the process named `ForzaHorizon6`.

See [`PRIVACY.md`](PRIVACY.md) and [`SECURITY.md`](SECURITY.md).

## Usage

1. Back up your FH6 save.
2. Put FH6 in offline mode.
3. Start FH6 and fully load into the world.
4. Run `FH6CarUnlockAll.exe` as administrator.
5. Confirm that a backup exists.
6. Select **UNLOCK ALL CARS**.
7. Open and close the Autoshow, change cars, or restart FH6 if the queued grants are not processed immediately.

Running the action again is designed to target only cars that remain missing.

## Download

Use a release asset from the repository's **Releases** page. Each release includes:

- `FH6CarUnlockAll-win-x64.zip`
- `SHA256SUMS.txt`

Development builds are also available as artifacts from the **Build** workflow.

## Build locally

Requirements are downloaded into the project folder; no global Visual Studio installation is required:

```text
BUILD_PORTABLE.bat
```

The script uses Microsoft's official portable .NET installer and restores packages only from `https://api.nuget.org/v3/index.json`. Output:

```text
dist\win-x64\FH6CarUnlockAll.exe
```

## Français

Cet outil Windows ajoute uniquement les voitures absentes de ton garage FH6. Il ignore celles déjà possédées et celles déjà en attente dans `Profile0_FreeCars`.

Utilise-le hors ligne, sauvegarde ta save avant de continuer, lance FH6 jusqu'au monde ouvert, puis exécute l'outil en administrateur et clique sur **UNLOCK ALL CARS**.

## Technical notes

The tool does not insert incomplete rows directly into `Profile0_Career_Garage`. It queues grants through `Profile0_FreeCars` and `ContentOffersMapping`, so FH6 creates the garage objects and metadata. More details are available in [`docs/HOW_IT_WORKS.md`](docs/HOW_IT_WORKS.md).

Memory/SQL code is derived from GPL-3.0 work credited in [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md). This repository remains GPL-3.0 and includes complete corresponding source code.
