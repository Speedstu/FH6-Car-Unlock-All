# FH6 Car Unlock All

Small Windows utility for adding missing Forza Horizon 6 cars to the game's free-car queue.

I made it to avoid manually editing the same tables over and over. It works against the running game's database, backs up the tables it changes, skips cars you already own/queued, and leaves the special ID `3300` alone.

Use it offline and back up your save first. Game updates can change internals and make this stop working.

## Use

1. Start Forza Horizon 6 and load your save.
2. Run `FH6CarUnlockAll.exe` as administrator.
3. Let it detect the game process.
4. Run the unlock action.
5. Go back in-game and claim the queued cars.

Some DLC/account-locked content can still be unavailable even if the database entry exists. This tool does not bypass platform ownership checks.

## Build

The easiest Windows build is:

```bat
BUILD_PORTABLE.bat
```

The portable executable ends up in:

```text
dist\win-x64\FH6CarUnlockAll.exe
```

The build script downloads the Microsoft .NET tooling it needs instead of requiring a machine-wide SDK install.

## How it works

The code finds the in-memory game database and updates `ContentOffersMapping` / `Profile0_FreeCars`. Before changing them it creates `_backup_FH6CarUnlockAll_*` tables.

More detail is in `docs/HOW_IT_WORKS.md`.

There is no telemetry or online service in the app. See `PRIVACY.md`, `SECURITY.md` and `THIRD_PARTY_NOTICES.md` for the boring but important bits.

GPL-3.0.
