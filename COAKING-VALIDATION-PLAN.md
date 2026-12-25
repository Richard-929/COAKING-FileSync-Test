# COAKING FileSync Validation Plan

## Purpose
Evaluate FolderSync as a possible replacement for the current GoodSync setup on one Windows 10/11 workstation.

## Production safety boundary
- Do not modify the upstream repository.
- Do not install or run this test build against production folders.
- Do not reference the live GoodSync source folders, mapped drives, or the real Seagate Hub.
- All CI tests must create disposable temporary directories and synthetic files.
- Keep GoodSync and all eight production jobs unchanged until formal acceptance.
- Never treat a missing source/share as an empty source.
- Keep the large-deletion guard enabled in all mirror tests.

## Target environment
- One Windows 10/11 workstation.
- Source data is on a company SMB share.
- Destination is a removable Seagate Hub drive.
- Eight independent one-way jobs.
- No historical-version retention requirement.
- Required: automatic incremental sync, startup reconciliation, reconnect recovery, clear logs, and safe failure behavior.

## Existing upstream baseline
- Upstream: https://github.com/BhoomilKalyani/FolderSync
- Baseline commit: d7281d22d067ea9113af8980598acd4f03f02733
- Existing CI: Windows latest, .NET 10, restore, Release build, xUnit.
- Existing tests cover sync engine, deletion guard, safety integration, watcher/debouncer, schedules, run locking, and configuration safety.
- Existing watcher tests use local temporary folders; they do not prove SMB server notification reliability or physical USB reconnect behavior.

## Test matrix

| ID | Scenario | Hosted CI | Office hardware | Pass criteria |
|---|---|---|---|---|
| T01 | New, modified, renamed files | Yes | Yes | Destination names and SHA-256 match expected |
| T02 | Source deletion in mirror mode | Yes | Yes | Only intended deletes; deletion guard stays enabled |
| T03 | Source root missing/unavailable | Yes | Yes | Fail/skip safely; never interpret unavailable source as empty |
| T04 | SMB disconnect and reconnect | Simulation only | Required | No false success; reconcile all missed changes after reconnect |
| T05 | USB unplug and reconnect | Simulation only | Required | Job waits while absent and resumes after correct device returns |
| T06 | Drive letter changes | Path simulation | Required | Must not write to an unrelated drive |
| T07 | Large file interrupted during copy | Partial | Required | Incomplete transfer is not reported as complete; next run repairs it |
| T08 | Eight jobs run concurrently | Yes, synthetic | Yes | No cross-job path contamination or overlapping destructive operations |
| T09 | Chinese names, long names, large files | Yes | Yes | Names, sizes, and SHA-256 match |
| T10 | Restart/sign-in recovery | Scheduler logic | Required | Startup reconciliation runs without manual intervention |
| T11 | Watcher buffer overflow/root unavailable | Unit/integration | Required | Missed events are caught by reconciliation or scheduled run |
| T12 | Wrong/empty source path | Yes | Yes | Destructive mirror is blocked |
| T13 | Source file still being written | Yes | Yes | No incomplete file is treated as a successful final copy |
| T14 | Multiple triggers at once | Yes | Yes | Single-run lock prevents overlapping runs |

## Required additional tests before acceptance
1. Test a missing source root with a non-empty destination and confirm the engine refuses destructive mirroring.
2. Test source-root access denied and transient I/O errors.
3. Test file copy interrupted mid-transfer, then rerun and compare hashes.
4. Test multiple independent pairs with one unavailable destination.
5. Test watcher unavailable-root retry and startup reconciliation.
6. Test eight synthetic jobs without using any production paths.
7. Test Unicode and long paths on Windows.

## Deployment decision gates
- Gate A: GitHub Windows CI build and all tests pass.
- Gate B: safety tests pass with synthetic directories.
- Gate C: office SMB and removable-drive tests pass on dedicated test folders.
- Gate D: shadow comparison against GoodSync output passes for a sustained period.
- Only after all gates pass may production migration be considered.

## Reporting
Every test report must distinguish:
- PASS: executed and passed.
- FAIL: executed and failed.
- NOT TESTED: no evidence yet.
- BLOCKED: requires physical office hardware or user action.

A green hosted CI run does not prove SMB/USB hardware behavior.
