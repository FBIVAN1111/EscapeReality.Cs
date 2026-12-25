# AutonomyConfig tests

Characterization pins current behavior; IntendedTests specifies proposed behavior and is expected to fail until implemented.
E = environment precedence; B = all-mode semantics. Both are provisional, not decisions.
Exclude E/B with --filter "provisional=null"; nonprovisional intended tests can still fail.

Load/Save accept optional paths. Warning, escalation-note and ConfigDir surfaces are not implemented.
The intended tests probe those surfaces through reflection and remain red until they exist.

Still needed: interrupted-write atomicity and blocked-run config-path message.

ReadOnlyDirectoryTests denies file creation via a temporary Windows ACL, then restores it.
It fails on the missing failure signal; its reflection probe must be adapted to the final Save result API.

Last runs: Characterization 35 passed; IntendedTests 6 passed, 18 failed; read-only case failed as expected.