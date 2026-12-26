# COAKING FileSync Test Report — 2026-12-26

## Result: hosted Windows CI passed

- Repository: Richard-929/COAKING-FileSync-Test
- Branch: coaking/validation-baseline
- Tested commit: 075c8fd856ece51c5e0359b133e7bc22a7c3a74b
- Workflow run: https://github.com/Richard-929/COAKING-FileSync-Test/actions/runs/51888227831
- Runner: GitHub-hosted Windows
- Build: passed
- Compiler warnings: 0
- Compiler errors: 0
- xUnit total: 519
- Passed: 519
- Failed: 0

## COAKING-specific tests included in this run

### CoakingValidationTests
1. Eight independent one-way pairs copy without cross-contamination.
2. A missing source folder never mirrors an empty tree over the destination.
3. A 16 MB file with a Chinese filename is copied with matching SHA-256.

### CoakingRecoveryTests
1. A missing source folder never clears a non-empty mirror destination.
2. One unavailable pair does not prevent an independent pair from syncing.
3. Unicode filenames and large file content are copied without changes.
4. Repeated reconciliation is idempotent after a missed change.

All seven COAKING-specific tests passed in the hosted Windows runner.

## What this proves

- The current fork builds successfully on a hosted Windows runner.
- The existing 512-test suite still passes.
- The added synthetic tests validate eight independent pair isolation, source-missing safety, Unicode/large-file integrity, independent-pair behavior, and repeat-run reconciliation against disposable local folders.

## What this does NOT prove

The hosted runner did not use COAKING's real SMB share or physical Seagate Hub. The following remain NOT TESTED:

- Real SMB server disconnect/reconnect and change notification behavior.
- Physical USB removal/reinsertion.
- Drive-letter reassignment and protection against writing to a different volume.
- Real workstation reboot/sign-in behavior with the intended network credentials.
- Long-running eight-job workload against the actual source share and target disk.
- Mid-transfer power loss on the real target device.

## Safety decision

Do not migrate the eight production GoodSync jobs based on this CI result alone. Keep GoodSync unchanged. Proceed to isolated office-hardware tests only after a dedicated test share and disposable test folder on a removable drive are prepared.
