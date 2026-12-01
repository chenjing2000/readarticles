# ReadArticles — Development handoff (2026-12-02)

## Current accepted baseline

- Repository: https://github.com/chenjing2000/readarticles; Windows workspace: `C:\Projects\ReadArticles`.
- [PR #40](https://github.com/chenjing2000/readarticles/pull/40) was squash-merged with explicit user approval into main at `4df18111e8c740363b15436cf00d999ce29b5469`, parent `e0c96f7a24bd2232e1e3e1567e1b770196bfcbfc`. Complete repository tree `de05b675e78f41610668d5be3075bce968cf58d0` equals the accepted feature head `8e292bee41b6398d32e70bc055596b409673da4c`. Final code/test candidate `284f6c7161fcd48827d3cf7f11d093df5a7f8233` differs from that feature head only in HANDOFF.md. Application subtree `038343edbece118e44dcf41cdac3515c0cac2c82`, tests, tools, fixed fixtures, SDK and workflow are unchanged through the merge and this documentation follow-up.
- Comprehensive review is accepted and closed. The documentation-only acceptance follow-up `adcbdac09a681709112d36fb4811555c727f8540` passed [main CI 46759864928](https://github.com/chenjing2000/readarticles/actions/runs/46759864928). The user synchronized local main to that commit, verified a clean worktree, the unchanged application tree and accepted EXE hash, and safely deleted the exact accepted `feature/comprehensive-review` tip locally and remotely. Remote verification confirmed only main and `feature/exercise` remained. Preserve `feature/exercise` at `fbca9d26d7c02e8edfba984256a8543897772429`, the previous PR #34 revert, all userdata and verified recovery copies.
- This subsequent documentation consistency pass does not change the accepted application, tests, fixtures, tools, SDK or workflow. Fetch the latest main and verify its documentation-only diff before new work; the source acceptance remains at `4df1811`. Historical baseline before review: [PR #39 handoff](https://github.com/chenjing2000/readarticles/blob/e0c96f7/docs/HANDOFF.md).

## Approved comprehensive review

| Batch | Scope and outcome |
| --- | --- |
| 1 — R01–R06, S01–S04 | Committed library persistence, notification identity, cancellable/incomplete scans, missing vs inaccessible companion handling, verified backup/recovery and blocked configuration persistence. Accepted candidate `9d968b9`. |
| 2 — R07–R10, R18 | Seek Changed notification, old-session check before deduplication, selection-only edit result updates, project-only PowerShell checks. Candidate `8d6b5a8`. |
| 3 — R11–R13 | Per-geometry-unit progress reuse, candidate preparation once per highlight recalculation, unchanged playback-control DOM writes skipped. Candidate `74cddc4`. R14/R15 deferred. |
| 4 — R16, R17, R19 | Extract ten sequential real-browser test stages without dropping assertions or creating extra browsers; add BackupChecks to Core once and Workflow to CI; synchronize documentation. Test/workflow implementation `f4600b7`, final fourth-batch candidate `a3b664c`. |
| Final F01/F02 | Pass the inspected vocabulary fingerprint into normal and recovery-copy backup calls; silently discard old-session actions, retaining current-session stale revision replies. Extend existing backup and real-browser regression checks without adding a new test host. Candidate `284f6c7`; application diff +2/-5 lines from `a3b664c`. Across the full review, application source net +60 lines; no new files, dependencies or persisted fields. |

## Final acceptance evidence

| Gate | Result |
| --- | --- |
| Final F01/F02 code CI at `284f6c7` | [46754004854](https://github.com/chenjing2000/readarticles/actions/runs/46754004854), 101/101 |
| Handoff-only feature head CI at `8e292be` | [46756448797](https://github.com/chenjing2000/readarticles/actions/runs/46756448797), 101/101 |
| Merged main push CI at `4df1811` | [46758597074](https://github.com/chenjing2000/readarticles/actions/runs/46758597074), job 143040859841, 101/101 |
| Feature head Windows Full/Workflow/Publish/PublishedApp | 139/139 reported checks, actual portable publish succeeded, clean worktree |
| Merged main Windows Full/Workflow/Publish/PublishedApp | 139/139 reported checks, actual portable publish succeeded, clean worktree |
| Manual acceptance | User-confirmed 29/29 primary items and 6/6 supplemental confirmations before merge, 5/5 post-merge smoke checks |

- The main CI log confirms 83 Core, 10 publication safeguards, 4 isolated logging and 4 Workflow checks, all ten browser stages, five passing outer groups, zero compiler warnings/errors, successful real portable publication and layout verification. Chromium shutdown diagnostic 1412 remains non-failing in CI and Windows runs.
- Each final Windows run reported 119 application + 10 publication safeguards + 2 read-only source + 4 Workflow + 4 PublishedApp = 139 checks; five Full groups passed with zero failed/skipped. Counts are reported checks, not a claim of disjoint assertions; browser stages and outer groups are not added. Windows SDK 10.0.403, Desktop Runtime 10.0.14.
- Pre-merge real Full report: `artifacts/reports/Full-20261202-061222.md`; transcript: `artifacts/logs/Final-Acceptance-20261202-061215.log`. The later `Full-20261202-061303.md` is Workflow's simulated report, not actual Full evidence.
- Post-merge real Full report: `artifacts/reports/Full-20261202-062314.md`; transcript: `artifacts/logs/Post-Merge-Acceptance-20261202-062308.log`. Full/Workflow/Publish/PublishedApp elapsed 35.14/4.90/6.57/2.62 seconds; these are run times, not controlled performance measurements. Fixed test inputs remained unchanged.
- Accepted local `dist/ReadArticles/ReadArticles.exe`: 1,708,255 bytes; SHA-256 on main `87A7BF3E49C1DF45F993A4C38D0902F7824A8C6244ABC93D8CA92BC86E8FA29F`. Pre-merge accepted EXE SHA-256 `1DB05BA837BE3402884EFEBF52494E43CEC0E1D6A4BF2F4316348B9D03344762` was verified before republishing. Each EXE hash was unchanged across its PublishedApp check. Equal source trees do not guarantee equal binary hashes across different commits/builds (SDK source-revision metadata is one possible explanation; binary-level cause was not isolated). The new EXE passed automatic and user-confirmed interactive acceptance. Retain recovery copies.
- Supplemental user confirmations covered executable identity, real M4A decoding, long recording display, detailed keyboard/slider interactions, display/data-protection details, and published EXE restart/logging. Post-merge confirmation covered startup and preserved data, Passage/vocabulary, audio and seeking, Script highlights, restart and settings recovery. No additional manual gate remains for this review.
- Earlier batches and their evidence are preserved in [pre-merge handoff](https://github.com/chenjing2000/readarticles/blob/8e292bee41b6398d32e70bc055596b409673da4c/docs/HANDOFF.md) and PR #40. No additional corrective batch is approved.

## Performance evidence and deferred work

- Independent synthetic Chromium A/B experiments on Linux and Windows established the function-level benefits of R11–R13. The subsequent actual-app diagnostic used identical 10,000 timed units, 1,000 vocabulary entries and 500 fragments in isolated test hosts.
- Four-round ABBA loading results: warmed opening 8.651 s -> 5.601 s (35.3% lower), Passage synchronous highlight recalculation 1902.65 -> 1249.2 ms (34.3% lower), first Script switch 2.830 -> 2.184 s. These are stress-fixture results, not ordinary article latency or display-completion measurements.
- Only 18 resource phases (A/B/B) were valid in the last diagnostic; fourth A run stopped on a process-exit race in the diagnostic sampler. Script JS time 1.541 -> 0.220 s and machine CPU 16.88% -> 15.36% are preliminary comparisons, not complete ABBA evidence. No reliable overall CPU or memory improvement is established. Script Layout remained about 11–12 s per 20 s playback phase; investigate range control, SVG invalidation and highlight geometry separately if approved. Do not infer a cause or memory leak from these results.
- Retain R11–R13 based on code review, deterministic regressions and measured loading/function-level improvements. Do not repeat expensive experiments or commit temporary diagnostic harnesses/results as part of this review. R14 (synchronous loading) and R15 (selection tracking) remain deferred.
- Cooperative cancellation cannot interrupt an already blocked filesystem call; external non-cooperating writers retain a final replacement race. The request identity and failure guards are not a claim of complete concurrency safety.

## Next work

- No pending application acceptance, merge or branch cleanup for PR #40. Only synchronization of this documentation consistency pass and verification of its documentation-only diff/CI remain for the current local checkout. No rebuild or re-publication is required for a verified documentation-only follow-up. Do not delete or modify `feature/exercise`, userdata, backups or the verified recovery EXEs.
- For a new change, first read [project contract](project-contract.md), [architecture](Application-Overview.md) and [project review skill](skills/project-code-review/SKILL.md). Use a new approved scope and branch. Keep the single WPF app/test project and WebView2 reader, existing data formats and dependency set.
- Follow [Testing](Testing.md), [Publishing](Publishing.md) and [documentation index](README.md). Retain historical evidence in Git/PRs rather than duplicating it in current specifications. R14/R15 and WebView2 Layout investigation require separate approval; do not repeat ABBA experiments merely to close this review.
