<!-- The Singularity Workshop moniker -->
<p align="center"><a href="https://github.com/TrentBest"><img src="https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg" alt="The Singularity Workshop animated moniker" width="720" /></a></p>

# FSM_REST Branch Reconciliation Ledger

**Snapshot date:** 2026-12-04  
**Comparison base:** `development` at `14e61563337b24f2399a1f0108120d2a23fab589`  
**Purpose:** Preserve useful branch-only work, identify stale branches, and give the repository owner a current manual cleanup decision. This ledger is evidence, not authorization to merge, delete, release, publish, deploy, or change `master`.

> **Sith policy:** the desired steady state is exactly `development` + `master`. `development` is active source; `master` is the released baseline. Branch deletion remains owner-controlled. No branch was deleted or rewritten during this audit.

## Live inventory and exact comparisons

GitHub's live branch search returned five branches. Comparisons below use the current development SHA above.

| Branch | Compare against development | Evidence / disposition |
|---|---:|---|
| `development` | baseline | Keep; active implementation branch. |
| `master` | released baseline | Keep; do not change as part of cleanup. |
| `chore/net10-dependency-alignment` | 1 ahead / 36 behind; merge base `8c390acb07e3d034c46571de56716f6f05185b50` | Open PR [#22](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/pull/22). Its sole file change upgrades `Microsoft.Extensions.Http` from `8.0.1` to `10.0.15`. Current development still has `8.0.1` in the .NET 10 adapter project. Preserve this branch and obtain fresh exact-head CI/reconcile it; do not delete or merge it as cleanup. |
| `docs/rest-textbook-theory` | 54 ahead / 76 behind; merge base `49bcc764f416deca5cff589143a3da4988fa961d` | Open draft PR [#17](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/pull/17), current head `8359fff44d8c9a66aadd5c4e6fe895fdd4632b38`. It contains valuable textbook chapters, teaching SVGs, a source-anchor diagram/checker, and a documentation checklist. Its diff also modifies the workflow, README, theory, and ledger. Rebase/port selected documentation onto current development while retaining net10/current package policy. PR body and its ledger snapshot are stale; exact-head CI for the current head is not established here. Preserve pending reconciliation; do not merge/delete. |
| `release-prep/fsm-rest-1.0.0` | 13 ahead / 647 behind; merge base `6c1f52ae4f614a63b1cccc82fc498e4d13667641` | Historical release candidate; associated PR #4 is closed/superseded. Not ready for deletion until the 13 branch-only commits are individually audited. Do not merge. |

## PR #22 — .NET 10 HttpClientFactory dependency

- [PR #22](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/pull/22) is open.
- Its unique change is limited to `src/FSM_REST.HttpClientFactory/FSM_REST.HttpClientFactory.csproj`, upgrading `Microsoft.Extensions.Http` from `8.0.1` to `10.0.15`.
- The current development project targets `.NET 10` but still references `8.0.1`; the PR change is therefore not yet present in development.
- The branch is 36 commits behind current development. Reconcile this one-line dependency change onto the current baseline and validate the exact resulting head before any merge decision.
- No package publication is authorized or implied.

## PR #17 — REST textbook and living SVG lessons

- [PR #17](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/pull/17) is open and draft.
- Current head recorded in the PR body: `8359fff44d8c9a66aadd5c4e6fe895fdd4632b38`. A previously verified CI run applies to an older head, not automatically to this head.
- The branch adds four theory chapters, conceptual teaching SVGs, a source-anchor contract diagram/checker, a documentation checklist, and README/theory links.
- Current comparison is 54 commits ahead / 76 behind. The complete branch diff is not safe to merge wholesale: its build workflow and repository assumptions predate the current net10/dependency baseline.
- Preserve the educational content; port/reconcile it against current development and run exact-head CI. Keep change-scoped branding claims distinct from repository-wide compliance.
- No merge, branch deletion, tag, deployment, force-push, or NuGet publication is authorized.

## Historical release branch — audited differences

The current comparison reports 13 branch-only commits and 647 commits behind development. The compare endpoint reports these changed paths:

- `.github/workflows/build.yml`: historical workflow targets .NET 8, builds the old solution path, and has a different publication trigger/gate than the current workflow.
- `src/FSM_REST/FSM_REST.csproj`: historical core targets `net8.0` and declares stable package version `1.0.0`; current development targets `net10.0` and is `0.1.0-alpha.5`.
- `src/FSM_REST/RestApiDescriptorExtensions.cs` and `src/FSM_REST/RestMicroBundle.cs`: removed on the historical branch. Do not restore these old composition adapters into core; current development keeps optional composition integration outside the core project.
- `docs/RELEASE_1_0.md` and `docs/assets/release-frontier.svg`: historical 1.0.0 release narrative and visual. Their 1.0.0/stable-prerequisite claims are not current verified facts.
- `README.md`, `docs/MICROBUNDLE.md`, `RestOperationBinding.cs`, and `RestDescriptorTests.cs`: additional historical edits/removals requiring commit-level review before any claim that all unique work is preserved.

The active `docs/RELEASE_CHECKLIST.md` preserves the durable release-verification criteria and explicitly records the current package-mode hold: published FSM_API `1.0.13` lacks the `FsmApi` facade used by current development; source integration against FSM_API development succeeds, but package mode fails. It also requires fresh exact-SHA CI and package-artifact inspection. The historical branch's stable 1.0.0 declaration and old workflow must not be treated as release evidence.

**Disposition:** preserve for now. The visible diff establishes that the branch is stale and carries obsolete target-framework/version/workflow assumptions; the 13 unique commits have not yet been inspected one by one. It is not ready for owner deletion.

## Current package / publication gate

- Current core project targets `.NET 10`, version `0.1.0-alpha.5`, and normally references published FSM_API `1.0.13`.
- Source-integration mode substitutes the FSM_API development project and has passed in the latest recorded workflow.
- Normal package mode fails because published FSM_API `1.0.13` does not expose the `FsmApi` facade used by `RestFsmExecutor`. Keep this a hard upstream compatibility gate; do not mask it or claim package readiness.
- The release checklist's older artifact hashes/runs are historical only. Fresh exact-SHA build/test in both dependency modes and inspection of the matching package artifacts are required before release review.
- NuGet publication remains separate and requires explicit owner approval.

## Shared Workshop destination coordination

StoryBuilder's coordinator has now agreed FSM_REST's place as the **Capability Exchange**, an instrument chamber in the Workshop's systems/integration wing. The visitor passage is:

**Threshold → Operation Lab → Exchange Console → Provider Hall → Evidence Bench → verified consumer destination → Workshop systems map.**

The browser Operation Lab and Exchange Console are offline explanatory models, not live requests and not .NET package execution. The Pages artifact build passed, but the deploy job was skipped; the new experience is build-validated, not newly deployed. The Evidence Bench must show the current FSM_API package mismatch rather than call the package release-ready. This is a visitor-navigation relationship, not a technical dependency edge.

Coordinator decision: [StoryBuilder #21 comment](https://github.com/TrentBest/StoryBuilder/issues/21#issuecomment-7401893936). FSM_REST's own Pages/coordination tracking remains in [issue #21](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/21).

## Manual completion checklist

- [ ] Reconcile PR #22's single dependency update onto current development and validate the exact resulting head; keep the PR/branch until a separate merge decision.
- [ ] Port the useful PR #17 textbook/theory/diagram/checklist content onto current development without restoring stale workflow or net8 assumptions; validate exact resulting head.
- [ ] Inspect all 13 branch-only commits on `release-prep/fsm-rest-1.0.0`, including source/test removals, README and MicroBundle changes, and release metadata. Only after confirming no unique accurate work remains should it be marked ready for owner deletion.
- [ ] Re-query the live branch inventory before any owner cleanup decision.
- [ ] Resolve the FSM_API published-package compatibility gate and obtain fresh exact-SHA package-mode + source-integration success.
- [ ] Keep Pages deployment and NuGet publication behind explicit owner authorization.

**No merge, branch deletion, tag, deployment, force-push, master change, secret setup, or NuGet publication is authorized by this ledger.**

<!-- THE SINGULARITY WORKSHOP FOOTER -->
<p align="center"><img src="https://raw.githubusercontent.com/TrentBest/FSM_API/master/Documentation/Branding/TheSingularityWorkshop.png" alt="The Singularity Workshop avatar" width="200" /></p>
