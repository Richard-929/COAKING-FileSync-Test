# COAKING FileSync Test Report — 2026-12-26

## Latest hosted Windows CI result: PASS

- Repository: Richard-929/COAKING-FileSync-Test
- Branch: coaking/validation-baseline
- Tested code commit: 713ed0ae1e811fa1e239e5a0657d771cd53765e8
- Latest CI after test and report changes: 51921674212
- Workflow: https://github.com/Richard-929/COAKING-FileSync-Test/actions/runs/51921674212
- Runner: GitHub-hosted Windows
- Release build: passed
- Compiler warnings: 0
- Compiler errors: 0
- xUnit total: 524
- Passed: 524
- Failed: 0

## COAKING-specific behavior covered
- Eight independent one-way additive backup pairs do not cross-contaminate.
- New files are copied.
- Modified files trigger a new watcher backup request.
- Source deletion is detected by the watcher, while additive backup mode retains the destination copy.
- Source rename keeps the old backup name and copies the new name.
- Missing source paths do not clear non-empty mirror destinations.
- Unicode and large-file contents are verified with SHA-256 in tests (this is test validation, not a requirement to ship MD5 features).
- Repeated reconciliation after missed changes is idempotent.
- An unavailable pair does not prevent an independent pair from copying.
- A previously unavailable watched folder is retried; when it returns, the affected backup pair is queued for reconciliation.

## User-approved scope
- Eight one-way backup jobs.
- Monitor mapped network drive folders for changes; backup new/modified files.
- A delay up to half a day is acceptable.
- Source deletion must not delete the destination backup copy.
- PC restart or share reconnection may be handled by later reconciliation.
- Immediate On-Folders-Connect trigger is not required.
- MD5/checksum feature is not required.
- Historical versions are not required.
- Destination must follow the same Seagate Hub when its drive letter changes; a different disk assigned the old letter must be rejected.
- Simple logs and failure notifications.
- No two-way sync, cloud storage, or complex conflict handling.

## What this proves
The fork builds on a hosted Windows runner and all 524 xUnit tests pass. The added tests cover local Windows file-watcher events and recovery after a previously unavailable local source folder returns.

## What remains unproven
Hosted CI does not prove:
- FileSystemWatcher reliability on the actual mapped SMB drive in the user's Windows sign-in session.
- Mapped-drive visibility when the app starts at sign-in.
- SMB disconnect/reconnect behavior on the office network.
- Physical Seagate Hub identity and recognition after drive-letter changes.
- USB removal/reinsertion and wrong-disk protection.
- Reboot recovery against the real eight source folders and target drive.
- The exact settings of all eight current GoodSync jobs; these still need to be inventoried before claiming full feature parity.

## Deployment blockers
1. Destination volume identity: current FolderSync source checks whether a drive letter is ready. It does not bind the configured destination to a stable physical volume identity or follow the same volume after a drive-letter change.
2. Office mapped-drive test: local FileSystemWatcher tests do not establish SMB notification reliability or mapped-drive visibility at user logon.
3. GoodSync job inventory: only partial context is available. Exact source/target, triggers, filters, and per-job deletion/backup settings for all eight jobs are not confirmed.

## Recommendation
FolderSync is the leading free, MIT-licensed candidate for the simplified one-way backup requirement. Do not yet replace GoodSync. First:
1. Obtain/export the eight GoodSync job settings and map them to eight additive FolderSync pairs.
2. Add the smallest possible destination-volume identity mechanism, preferably using a Windows volume GUID path so the same Seagate volume remains addressable after drive-letter changes; block writes if the expected volume is absent.
3. Test on a dedicated office SMB test share and a disposable folder on the Seagate Hub.
4. Run the candidate alongside GoodSync in a non-destructive comparison period, then decide migration.

No production GoodSync configuration has been changed. No office hardware tests have been performed.
