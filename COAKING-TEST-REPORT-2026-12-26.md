# COAKING FileSync Test Report — 2026-12-26

## Latest hosted Windows CI result: PASS

- Repository: Richard-929/COAKING-FileSync-Test
- Branch: coaking/validation-baseline
- Tested commit: 3511e5a5ece0ac0a3bbc1ba1ae3066e91bd0744b
- Pull-request workflow: https://github.com/Richard-929/COAKING-FileSync-Test/actions/runs/51903481298
- Push workflow: https://github.com/Richard-929/COAKING-FileSync-Test/actions/runs/51903476644
- Runner: GitHub-hosted Windows
- Release build: passed
- Compiler warnings: 0
- Compiler errors: 0
- xUnit total: 523
- Passed: 523
- Failed: 0

## COAKING-specific behavior covered

- Eight independent one-way backup pairs do not cross-contaminate.
- New files are copied.
- Modified files trigger a new watcher backup request.
- Source deletion is detected by the watcher, while additive backup mode retains the destination copy.
- Source rename keeps the old backup name and copies the new name.
- Missing source paths do not clear non-empty mirror destinations.
- Unicode and large-file contents are verified with SHA-256.
- Repeated reconciliation after missed changes is idempotent.
- An unavailable pair does not prevent an independent pair from copying.

## What this proves

The fork builds on a hosted Windows runner and all 523 xUnit tests pass. The added watcher tests now separately cover file modification and source deletion event detection on local temporary Windows directories.

## What remains unproven

Hosted CI does not prove:
- FileSystemWatcher reliability on the actual mapped SMB drive in the user's Windows sign-in session.
- Mapped-drive visibility when the application starts at sign-in.
- SMB disconnect/reconnect and recovery behavior on the office network.
- Physical Seagate Hub identity and recognition after drive-letter changes.
- USB removal/reinsertion and wrong-disk protection.
- Reboot recovery against the real eight source folders and target drive.
- Any GoodSync feature that has not yet been inventoried from the user's actual eight job settings.

## Current deployment blockers

1. Destination drive identity: current PathUtil.DriveAvailable checks whether the drive letter is ready; it does not bind a configured destination to a stable physical volume identity. A different disk assigned the same letter could be mistaken for the expected target. Same Seagate disk appearing under a new letter is not automatically found.
2. Mapped SMB monitoring: current watcher uses FileSystemWatcher and retries unavailable roots every 30 seconds. Existing hosted tests use local temporary folders; mapped network change notifications and logon mapping visibility require office validation.
3. GoodSync baseline inventory: the exact settings of all eight current jobs are not yet documented. Do not assume unverified GoodSync features are unused.

## Recommended next step

Do not add more general-purpose features. First inventory the eight GoodSync jobs and determine the exact behaviors to retain. Then, on a dedicated office test folder, verify mapped-drive monitoring and reconnect behavior, and implement only the minimal volume-identity check needed for the Seagate destination.

## Safety decision

Do not migrate or disable GoodSync based on hosted CI alone. Keep the eight production jobs unchanged until the mapped-drive and removable-drive tests pass and the GoodSync job inventory is complete.
