# COAKING FileSync — Engineering Blockers

Updated: 2026-12-26

## BLOCKER-01: Destination drive identity is not bound to a sync pair

### Evidence from current source
PathUtil.DriveAvailable(path) currently:
- resolves the path root with Path.GetPathRoot;
- for a UNC path, checks Directory.Exists(root);
- for a drive-letter path, checks only new DriveInfo(root).IsReady.

It does not compare the attached volume against a stored volume identity (for example, volume serial number or another stable device identifier).

### Why this matters to COAKING
The target is a removable Seagate Hub currently mounted as G:. If G: is later assigned to a different ready disk, a check of DriveInfo("G:").IsReady may succeed even though the intended Seagate volume is absent. A sync could then write to the wrong disk. The current missing-drive handling does not prove that the correct physical target is attached.

### Required remediation before office deployment
1. At pair configuration time, capture and persist a stable destination-volume identity for removable-drive destinations.
2. Before every sync, resolve the configured path and compare the attached volume identity with the stored identity.
3. If the volume identity differs, block the pair. Do not create folders, copy, mirror, or delete anything.
4. Display a clear “wrong drive attached / expected Seagate volume not found” status and log the expected and observed non-sensitive identifiers.
5. Provide an explicit rebind action for an intentional disk replacement; never silently accept a different volume.
6. Add Windows tests for: expected volume present; drive letter changed but same volume; same drive letter now assigned to another volume; disk absent; and two removable drives attached.

### Acceptance status
BLOCKED — not tested against physical devices and not implemented in the current upstream source.

## BLOCKER-02: SMB watcher behavior is not proven on COAKING's share

The watcher uses FileSystemWatcher and retries unavailable roots. Existing hosted tests use local temporary directories. This does not establish that the actual SMB server forwards notifications reliably under disconnects, reconnects, or notification-buffer overflow.

### Required office validation
- Test the actual UNC path, not only a mapped drive.
- Disconnect and restore the SMB share while files are changed.
- Confirm missed events are reconciled by scheduled/startup sync.
- Confirm inaccessible or empty-looking source roots never trigger destructive mirror behavior.

### Acceptance status
NOT TESTED — requires a dedicated test share and office network.

## Deployment decision
These blockers do not invalidate the hosted CI result. They do prevent approval for replacing the eight production GoodSync tasks. Keep GoodSync unchanged until both blockers are resolved and the dedicated office tests pass.
