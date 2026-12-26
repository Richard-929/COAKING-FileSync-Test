# COAKING FileSync Validation Plan

## Purpose
Evaluate a simple, one-way, real-time backup tool for one Windows 10/11 workstation. This is backup, not two-way synchronization or mirror replication.

## Required operating behavior
- Source: Windows mapped network drive letters (for example Z: or Y:) visible to the signed-in Windows user.
- Destination: Seagate Hub removable drive (currently G:).
- Eight independent source-to-destination backup jobs.
- Watch source folders continuously. When a file is created or changed, back it up automatically after the file has finished writing.
- Copy only new or changed files.
- Never propagate source deletions to the destination. A source-side deletion must not delete the backup copy.
- No two-way sync, conflict resolution, cloud storage, or historical-version feature is required.
- On login/startup, run a reconciliation scan so changes missed while the PC was off are backed up.
- If the mapped drive is temporarily unavailable, retry/reconnect and reconcile when it returns.
- If the destination drive is absent, wait; when it returns, reconcile pending changes.
- Keep a simple success/failure log and make failures visible.
- Use a simple GUI if it materially reduces maintenance; avoid custom complexity.

## Production safety boundary
- Do not modify the upstream repository.
- Do not install or run this test build against production folders.
- Do not reference the live GoodSync source folders, mapped drives, or the real Seagate Hub in CI.
- All CI tests must use disposable temporary directories and synthetic files.
- Keep GoodSync and all eight production jobs unchanged until formal acceptance.
- Never interpret a missing/unavailable source as an empty source.
- No test or production configuration may use mirror/delete behavior.

## Existing upstream baseline
- Upstream: https://github.com/BhoomilKalyani/FolderSync
- Baseline commit: d7281d22d067ea9113af8980598acd4f03f02733
- Existing CI: Windows latest, .NET 10, restore, Release build, xUnit.
- Existing tests cover sync engine, deletion guard, safety integration, watcher/debouncer, schedules, run locking, and configuration safety.
- Existing watcher tests use local temporary folders; they do not prove mapped SMB drive notification reliability.

## Test matrix

| ID | Scenario | Hosted CI | Office hardware | Pass criteria |
|---|---|---|---|---|
| T01 | New file created in watched source | Yes | Yes | Automatically copied without manual run |
| T02 | Existing source file modified | Yes | Yes | Updated bytes reach destination; SHA-256 matches |
| T03 | Source file renamed | Yes | Yes | New name is backed up; old destination copy is retained (no deletion) |
| T04 | Source file deleted | Yes | Yes | Destination backup copy remains untouched |
| T05 | File is still being written | Yes | Yes | Wait/debounce until stable; do not mark partial copy as complete |
| T06 | Mapped SMB drive disconnect/reconnect | Simulation only | Required | Watcher recovers; missed changes are reconciled after reconnect |
| T07 | Mapped drive unavailable at sign-in | Simulation only | Required | Retry/reconcile after mapping becomes available in the user's session |
| T08 | Destination USB drive unplug/replug | Simulation only | Required | Wait while absent; resume only when expected destination is available |
| T09 | Destination drive letter changes | Path simulation | Required | Do not write to an unrelated disk |
| T10 | PC shutdown/restart | Scheduler logic | Required | Startup reconciliation backs up changes made while PC was off |
| T11 | Watcher buffer overflow / missed notification | Unit/integration | Required | Reconciliation scan catches missed changes |
| T12 | Eight independent jobs | Yes, synthetic | Yes | No cross-job path contamination or overlapping runs |
| T13 | Chinese names, long names, large files | Yes | Yes | Names and SHA-256 content match |
| T14 | Source path typo, unavailable root, access denied | Yes | Yes | Fail safely; never treat unavailable source as empty |
| T15 | Repeated change events / multiple triggers | Yes | Yes | Debounce and single-run lock prevent duplicate/overlapping copies |

## Required additional tests before acceptance
1. Test source watcher behavior against a mapped SMB drive in the actual signed-in Windows session.
2. Test changes made while the mapped drive is disconnected, then restore the mapping and verify reconciliation.
3. Test destination USB removal and reinsertion, including a changed drive letter.
4. Test that destination volume identity is verified before writing, so another disk assigned the same letter is not mistaken for Seagate Hub.
5. Test source deletion never deletes the destination copy.
6. Test large-file writes settle before copying and verify SHA-256.
7. Test startup reconciliation after PC shutdown.
8. Test eight synthetic backup jobs without production paths.
9. Test access denied, transient I/O errors, and watcher buffer overflow.

## Deployment decision gates
- Gate A: GitHub Windows CI build and synthetic tests pass.
- Gate B: mapped SMB watcher and reconnect tests pass on a dedicated office test share.
- Gate C: removable-drive identity and reconnect tests pass on a disposable test folder on the Seagate Hub.
- Gate D: shadow comparison against GoodSync output passes for a sustained period.
- Only after all gates pass may production migration be considered.

## Reporting
Every test report must distinguish PASS, FAIL, NOT TESTED, and BLOCKED.
A green hosted CI run does not prove mapped SMB or physical USB behavior.
