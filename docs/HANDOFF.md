# ReadArticles — Development handoff (2026-12-02)

## Current baseline

- Repository: https://github.com/chenjing2000/readarticles; Windows workspace: `C:\Projects\ReadArticles`.
- Main remains `e0c96f7a24bd2232e1e3e1567e1b770196bfcbfc` (documentation follow-up to the accepted PR #39). Prior punctuation delivery and acceptance: [historical handoff](https://github.com/chenjing2000/readarticles/blob/e0c96f7/docs/HANDOFF.md).
- [PR #40](https://github.com/chenjing2000/readarticles/pull/40), branch `feature/comprehensive-review`, is open and unmerged. The accepted third-batch application source is `74cddc45b7cff0a9c8df1210cdddb193c05fd45d`, application subtree `13db60e7e0b547f9725a1c482df2715ef17861d3`. Fourth-batch candidate `a3b664c` preserves that subtree exactly. The separately approved final F01/F02 follow-up changes only vocabulary backup fingerprint arguments and old-session action rejection in application code; compare the final application diff against `a3b664c` before accepting or merging.
- Preserve `feature/exercise` at `fbca9d26d7c02e8edfba984256a8543897772429`, the previous PR #34 revert, user data and verified recovery copies. Do not merge PR #40 without separate authorization.

## Approved comprehensive review

| Batch | Scope and outcome |
| --- | --- |
| 1 — R01–R06, S01–S04 | Committed library persistence, notification identity, cancellable/incomplete scans, missing vs inaccessible companion handling, verified backup/recovery and blocked configuration persistence. Accepted candidate `9d968b9`. |
| 2 — R07–R10, R18 | Seek Changed notification, old-session check before deduplication, selection-only edit result updates, project-only PowerShell checks. Candidate `8d6b5a8`. |
| 3 — R11–R13 | Per-geometry-unit progress reuse, candidate preparation once per highlight recalculation, unchanged playback-control DOM writes skipped. Candidate `74cddc4`. R14/R15 deferred. |
| 4 — R16, R17, R19 | Extract ten sequential real-browser test stages without dropping assertions or creating extra browsers; add BackupChecks to Core once and Workflow to CI; synchronize documentation. Test/workflow implementation `f4600b7`, subsequent documentation and diagnostic-output refinement in this follow-up. |
| Final F01/F02 | Pass the inspected vocabulary fingerprint into normal and recovery-copy backup calls; silently discard old-session actions, retaining current-session stale revision replies. Extend existing backup and real-browser regression checks without adding a new test host. |

## Verified evidence (before final follow-up acceptance)

- Batch 1 `9d968b9`: [CI](https://github.com/chenjing2000/readarticles/actions/runs/46654011088) 87 distinct checks passed; user-reported Windows Full/Workflow/PublishedApp 138/138 as previously reported; focused manual 16/16. See PR #40 for details.
- Batch 2 `8d6b5a8`: [CI](https://github.com/chenjing2000/readarticles/actions/runs/46661964181) 87/87; Windows 139/139, successful portable publication after closing a locked EXE. Focused manual 14/14 not explicitly reported.
- Batch 3 `74cddc4`: [CI](https://github.com/chenjing2000/readarticles/actions/runs/46671610075) 87/87, zero build warnings/errors, real DOM and portable publication/layout passed. User-reported Windows Full 119/119 application, 10/10 publish safeguards, 2/2 read-only source checks, five outer groups passed, Workflow 4/4 and PublishedApp 4/4. Total 139 reported checks (excluding outer groups); portable build 2.9 s, clean worktree. Report `artifacts/reports/Full-20261202-001706.md`. Third-batch manual checks still pending.
- Chromium shutdown diagnostic 1412 appeared without failing tests. General manual release checklist has not been reported complete. Do not treat hosted CI, automated results or historical focused manual acceptance as a substitute.
- Fourth-batch [initial CI](https://github.com/chenjing2000/readarticles/actions/runs/46690338890) at `f4600b7` and [final CI](https://github.com/chenjing2000/readarticles/actions/runs/46691021720) at `a3b664c` both passed 101 reported checks: 83 Core, 10 publication safeguards, 4 isolated log checks, 4 Workflow. All ten browser stages ran, with no compiler warnings/errors or failed/skipped tests. Application, fixed fixture and SDK hashes match `74cddc4`. The final F01/F02 head requires fresh CI and local acceptance; reported counts should remain unchanged. Record verified evidence in PR #40.

## Performance evidence and deferred work

- Independent synthetic Chromium A/B experiments on Linux and Windows established the function-level benefits of R11–R13. The subsequent actual-app diagnostic used identical 10,000 timed units, 1,000 vocabulary entries and 500 fragments in isolated test hosts.
- Four-round ABBA loading results: warmed opening 8.651 s -> 5.601 s (35.3% lower), Passage synchronous highlight recalculation 1902.65 -> 1249.2 ms (34.3% lower), first Script switch 2.830 -> 2.184 s. These are stress-fixture results, not ordinary article latency or display-completion measurements.
- Only 18 resource phases (A/B/B) were valid in the last diagnostic; fourth A run stopped on a process-exit race in the diagnostic sampler. Script JS time 1.541 -> 0.220 s and machine CPU 16.88% -> 15.36% are preliminary comparisons, not complete ABBA evidence. No reliable overall CPU or memory improvement is established. Script Layout remained about 11–12 s per 20 s playback phase; investigate range control, SVG invalidation and highlight geometry separately if approved. Do not infer a cause or memory leak from these results.
- Retain R11–R13 based on code review, deterministic regressions and measured loading/function-level improvements. Do not repeat expensive experiments or commit temporary diagnostic harnesses/results as part of this review. R14 (synchronous loading) and R15 (selection tracking) remain deferred.
- Cooperative cancellation cannot interrupt an already blocked filesystem call; external non-cooperating writers retain a final replacement race. The request identity and failure guards are not a claim of complete concurrency safety.

## Next acceptance gate

1. Verify final PR head and CI, inspect the exact final diff, confirm the application diff from `a3b664c` is limited to F01/F02 and the fixed fixtures/SDK remain unchanged.
2. Run Windows Full, Workflow, Publish and PublishedApp per [Testing](Testing.md) and [Publishing](Publishing.md); use an isolated library for destructive operations. Explicitly record second/third-batch focused manual checks and general release manual checks. Verify the branch/commit and clean worktree.
3. Only after separate approval, squash-merge PR #40, compare merged tree, verify main CI and Windows acceptance, then clean up the merged branch without touching `feature/exercise`.

Follow [project contract](project-contract.md), [architecture](Application-Overview.md) and the [project review skill](skills/project-code-review/SKILL.md). Keep the single WPF app/test project and WebView2 reader, existing data formats and dependency set. Keep historical details in Git/PRs and current behavior in the owning documents linked by [the documentation index](README.md).
