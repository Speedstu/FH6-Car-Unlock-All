# How the grant path works

Directly inserting incomplete rows into `Profile0_Career_Garage` can produce invalid instance identifiers or missing metadata. This tool instead uses FH6's own grant path:

- `ContentOffersMapping` describes the car-content grant.
- `Profile0_FreeCars` queues the car.
- FH6 consumes that queue and creates the garage instance itself.

The source set is `Data_Car`, excluding special ID `3300`. Every candidate is filtered with `NOT EXISTS` against `Profile0_Career_Garage`, and the queue is filtered against `Profile0_FreeCars`. Existing content mappings are also preserved. Running the tool repeatedly therefore targets only entries that remain missing or unqueued.

Before modifying the two grant tables, the application creates one-time backup tables:

- `_backup_FH6CarUnlockAll_FreeCars`
- `_backup_FH6CarUnlockAll_ContentOffersMapping`

`CREATE TABLE IF NOT EXISTS` preserves the original first-run snapshot rather than overwriting it on later runs.

## Process access

The tool requests only the process rights required to:

- query FH6 modules;
- read and write FH6 memory;
- allocate temporary memory;
- create a short-lived thread that calls the game's SQL function.

Temporary allocations are released after the remote SQL call completes. If the remote thread times out, the tool intentionally avoids freeing memory that may still be in use and instructs the user to restart FH6.
