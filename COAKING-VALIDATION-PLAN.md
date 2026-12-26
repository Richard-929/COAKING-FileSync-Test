# COAKING FileSync Validation Plan

## Purpose
Evaluate a simple, one-way, real-time backup replacement for the current GoodSync jobs on one Windows 10/11 workstation.

## User-confirmed requirements (2026-12-26)
- Real-time monitoring is required: a source change should trigger backup automatically.
- Backup delay is not critical; the user accepts delays up to half a day. Prefer simple, reliable monitoring plus periodic reconciliation rather than complex low-latency tuning.
- Changes made while the PC is off may be backed up after the next startup/login. This is acceptable.
- The destination Seagate Hub may receive a different drive letter. The software must identify the same physical volume and continue safely; it must not mistake a different disk assigned the old letter for the Seagate Hub.
- Source files are on Windows mapped network drive letters visible to the signed-in user.
- Destination is the Seagate Hub removable drive.
- Eight independent one-way backup jobs.
- Copy new and changed files only.
- Never propagate source deletions to the destination. If a source file is deleted or renamed, the existing backup copy remains; a renamed/new source file is also copied under its new name.
- No two-way sync, conflict resolution, cloud storage, or historical-version retention is required.
- Keep a simple success/failure log and visible failure notification.
- Keep the interface and maintenance simple.

## Production safety boundary
- Do not modify the upstream repository.
- Do not install or run this test build against production folders.
- Do not reference live GoodSync source folders, mapped drives, or the real Seagate Hub in CI.
- All CI tests use disposable temporary directories and synthetic files.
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
| T03 | Source file renamed | Yes | Yes | New name is backed up; old destination copy remains |
| T04 | Source file deleted | Yes | Yes | Destination backup copy remains untouched |
| T05 | File still being written | Yes | Yes | Wait until stable; do not mark partial copy as complete |
| T06 | Mapped drive disconnect/reconnect | Simulation only | Required | Watcher/reconciliation catches missed changes after reconnect |
| T07 | Mapped drive unavailable at sign-in | Simulation only | Required | Retry/reconcile after mapping becomes available in the user's session |
| T08 | Destination USB drive unplug/replug | Simulation only | Required | Wait while absent; resume only when expected volume returns |
| T09 | Destination drive letter changes | Path simulation | Required | Same physical volume is recognized; different disk at old letter is blocked |
| T10 | PC shutdown/restart | Scheduler logic | Required | Startup/login reconciliation backs up changes made while PC was off |
| T11 | Watcher notification missed/buffer overflow | Unit/integration | Required | Periodic reconciliation catches missed changes; half-day delay is acceptable |
| T12 | Eight independent jobs | Yes, synthetic | Yes | No cross-job path contamination or overlapping runs |
| T13 | Chinese names, long names, large files | Yes | Yes | Names and SHA-256 content match |
| T14 | Source path typo, unavailable root, access denied | Yes | Yes | Fail safely; never treat unavailable source as empty |
| T15 | Repeated change events / multiple triggers | Yes | Yes | Debounce and single-run lock prevent duplicate/overlapping copies |

## Required additional tests before acceptance
1. Test that source deletion does not delete the destination backup copy.
2. Test that source rename copies the new filename while retaining the old backup filename.
3. Test that file modifications update the destination and SHA-256 matches.
4. Test source watcher behavior against a mapped SMB drive in the actual signed-in Windows session.
5. Test changes made while the mapped drive is disconnected, then restore the mapping and verify reconciliation.
6. Test destination USB removal/reinsertion, including a changed drive letter.
7. Verify the destination volume identity before writing; same volume with a new drive letter is accepted, a different volume at the old letter is blocked.
8. Test large-file writes settle before copying and verify SHA-256.
9. Test startup/login reconciliation after PC shutdown.
10. Test eight synthetic backup jobs without production paths.
11. Test access denied, transient I/O errors, and watcher buffer overflow.

## Deployment decision gates
- Gate A: GitHub Windows CI build and synthetic tests pass.
- Gate B: mapped SMB monitoring and reconnect tests pass on a dedicated office test share.
- Gate C: removable-drive identity and reconnect tests pass on a disposable test folder on the Seagate Hub.
- Gate D: shadow comparison against GoodSync output passes for a sustained period.
- Only after all gates pass may production migration be considered.

## Reporting
Every test report must distinguish PASS, FAIL, NOT TESTED, and BLOCKED.
A green hosted CI run does not prove mapped SMB or physical USB behavior.

## Source-code review notes — 2026-12-26
- Real-time monitoring is optional in FolderSync and is OFF by default; it must be enabled in Settings.
- The watcher uses FileSystemWatcher and waits for the source folder to be quiet for 15 seconds to 10 minutes (the implementation clamps the value to 5–3600 seconds; the UI presets are 15 seconds through 10 minutes).
- The app must remain running in the Windows notification area for continuous monitoring. Closing the main window keeps it in the tray; fully exiting the app stops watching.
- If a watched root is unavailable, the watcher retries to establish it every 30 seconds.
- Scheduled logon/unlock tasks run as the current user with an InteractiveToken. This is favorable for mapped drives created in that user's session, but the actual mapped-drive visibility must be verified on the office PC.
- The project also supports daily/monthly scheduled sync and missed-run recovery through Windows Task Scheduler. Startup/logon reconciliation is available, but it does not replace validation of the mapped drive's availability at logon.
- Current destination drive detection checks whether the drive letter is ready. It does NOT bind the destination to a stable physical volume identity. A drive-letter change to the same Seagate disk is not automatically resolved by the current implementation.
- Existing GitHub CI uses temporary local directories. It cannot establish SMB notification reliability, mapped-drive logon visibility, or USB identity/reconnect behavior.

## Operational implication for COAKING
The simplest viable configuration, if the remaining hardware checks pass, is: FolderSync starts at user sign-in and remains in the tray; real-time watch is enabled for the eight mapped source folders; changes are debounced before copying; a daily/logon reconciliation catches changes missed while the PC was off or a share was unavailable; destination is checked before any write. No mirror mode, no source-delete propagation, and no historical versions.

## GoodSync official feature baseline — 2026-12-26
Official GoodSync manual documents these relevant job-level controls:
- Job type: Backup Left to Right or Backup Right to Left (one-way), or two-way sync.
- Propagate Deletions: enabled by default; can be disabled for one-way backup.
- Auto triggers: On File Change, On Folders Connect, On GoodSync Start, Periodically (On Timer), On Logoff, On Schedule, and unattended execution.
- On File Change: supports Windows local file systems and Windows network shares, with caveats for NAS devices that do not report change notifications correctly.
- On Folders Connect: checks folder availability about every 3 minutes; removable-volume insertion/ejection can accelerate detection.
- Portable Paths: =VolumeName:\\folder identifies a removable volume by its volume label rather than drive letter.
- File comparison can optionally use MD5 checksums; checksum verification after copy is also available.
- Job-level filters, left/right folder options, and scripts/reporting are available.
- GoodSync can retain deleted/replaced files in its _gsdata_/_saved_ folder when Recycled/History is enabled.

These are documented product capabilities, NOT confirmation that the user's eight jobs currently use each feature. The actual eight job settings remain the baseline to inventory.

## Candidate gap assessment from source review
- FolderSync one-way additive backup can meet the basic no-delete behavior.
- FolderSync real-time monitoring is optional and requires the app to stay running in the tray.
- FolderSync currently has no demonstrated equivalent to GoodSync Portable Paths. It checks whether a drive letter is ready, but does not resolve a destination by volume label or stable volume GUID.
- FolderSync has logon/unlock and daily/monthly scheduling, but no equivalent documented dedicated On Folders Connect job trigger; its watcher retries inaccessible roots every 30 seconds and scheduled/logon reconciliation can catch up.
- FolderSync uses Robocopy size/time comparison with /FFT; current code does not demonstrate GoodSync-equivalent MD5 compare-and-verify as a standard sync setting.
- GoodSync's advanced features such as block-level transfer, open-file/VSS handling, scripts, and detailed filters should only be treated as required if the user's current jobs actually use them.

## Current candidate gaps to present to user
1. Removable destination follows its volume when drive letter changes: FolderSync lacks this today. Proposed simple route is a portable volume path or a stable Windows volume GUID path; do not invent a complicated disk-management subsystem.
2. Reconnect trigger: FolderSync retries watcher roots every 30 seconds and has logon/scheduled reconciliation, but does not clearly match GoodSync's On Folders Connect behavior.
3. MD5/checksum verification: GoodSync offers it; FolderSync's normal transfer path currently relies primarily on Robocopy size/time comparison. Ask user only if the current GoodSync jobs have checksum comparison enabled.
4. File-change monitoring: FolderSync has a watcher, but actual mapped network drive notifications still require office testing.

## User-approved feature trade-offs — 2026-12-26
- Folder reconnect: no immediate connect-event trigger is required; periodic reconciliation is acceptable, provided it reliably catches missed changes within the user's accepted window (up to half a day).
- MD5/checksum verification: not required for this deployment.
- Historical versions / deleted-file recovery: not required. Keep additive backup behavior so source deletions do not delete destination copies; no version-retention subsystem is needed.
- Retain the requirement to identify the same Seagate Hub when its drive letter changes, and block writes to a different disk assigned the former letter.

## Simplified acceptance target
1. Eight one-way additive backup jobs.
2. Watch the eight mapped source folders while the app is running in the user's Windows session.
3. Copy new and changed files automatically; delay up to half a day is acceptable.
4. Source deletion does not delete the destination backup copy.
5. After PC restart, mapped-drive restoration, or destination-drive reconnection, a periodic/startup reconciliation catches missed files.
6. Identify the Seagate Hub by stable volume identity, not only by drive letter.
7. Simple logs and failure notification.
8. No MD5 feature, historical versions, two-way sync, or immediate On-Folders-Connect trigger is required.
