<!-- The Singularity Workshop moniker -->
<p align="center"><a href="https://github.com/TrentBest"><img src="https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg" alt="The Singularity Workshop animated moniker" width="720" /></a></p>

# FSM_REST Branch Reconciliation Ledger

**Snapshot date:** 2026-12-09  
**Comparison base:** `development` at `c5f91616a0cfa6c1f5c0f796366790dcd6aa3937` (domain/documentation refresh and Evidence Bench / StoryBuilder handoff updates)  
**Purpose:** Preserve useful branch-only work, identify stale branches, and give the repository owner a current manual cleanup decision. This ledger is evidence, not authorization to merge, delete, release, publish, deploy, or change `master`.

> **Sith policy:** the desired steady state is exactly `development` + `master`. `development` is active source; `master` is the released baseline. Branch deletion remains owner-controlled. No branch was deleted or rewritten during this audit.

## Current status addendum — 2026-12-26

This ledger's branch comparisons and historical sections below are pinned snapshots, not live CI assertions. The live branch inventory was re-queried on 2026-12-26 and still contains exactly five branches: `development`, `master`, `chore/net10-dependency-alignment`, `docs/rest-textbook-theory`, and `release-prep/fsm-rest-1.0.0`. Sith Policy remains non-compliant until the three extra branches are reconciled and the owner authorizes cleanup. No branch was deleted or rewritten; `master` remains untouched.

The previously recorded Pages deploy is no longer the current deployment state: the Observatory has since deployed successfully from `development` (Pages run #222, build and deploy jobs succeeded). The package validation and CiAi evidence runs recorded with that deployment also succeeded; Sith Policy failed only on the five-branch rule. See [the current Observatory station](https://trentbest.github.io/TheSingularityWorkshop.FSM_REST/observatory.html) and [issue #24's latest verification note](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/24#issuecomment-7901864750).

A metadata-only TNM discovery script and isolated Actions workflow are now being added on `development`. Until an actual workflow artifact contains a catalogue response, the Elliott Bay query remains an unverified discovery recipe—not evidence of an intersecting lidar tile. This workflow does not publish Pages or download large terrain files. NuGet remains frozen; no package was published.

## Live inventory and exact comparisons

GitHub's live branch inventory returns five branches: `chore/net10-dependency-alignment`, `development`, `docs/rest-textbook-theory`, `master`, and `release-prep/fsm-rest-1.0.0`. The exact-two-branch Sith policy is therefore **NON-COMPLIANT**. Comparisons below are pinned to the exact development SHA above; subsequent documentation and Pages commits do not change the branch inventory; ahead/behind counts remain pinned to this comparison base. Branch deletion remains an owner action.

| Branch | Compare against development | Evidence / disposition |
|---|---:|---|
| `development` | baseline | Keep; active implementation branch. |
| `master` | released baseline | Keep; do not change as part of cleanup. |
| `chore/net10-dependency-alignment` | 1 ahead / 172 behind; merge base `8c390acb07e3d034c46571de56716f6f05185b50` | Branch head `0198cb980e3f9bb190b4abd26ad80bf40e28abab`; open PR [#22](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/pull/22). Its `Microsoft.Extensions.Http` 10.0.15 dependency is already present on development. The branch is stale/redundant; do not merge it. PR/branch cleanup remains owner-controlled. |
| `docs/rest-textbook-theory` | 54 ahead / 212 behind; merge base `49bcc764f416deca5cff589143a3da4988fa961d` | Branch head `8359fff44d8c9a66aadd5c4e6fe895fdd4632b38`; open draft PR [#17](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/pull/17). The textbook, four chapters, four conceptual SVGs, source-anchor diagram/checker, and reader links have been selectively ported to development. The branch still carries a documentation checklist/branding verifier needing reconciliation plus stale workflow, README, and ledger changes. Do not merge wholesale. Current PR-head CI is not established; preserve pending owner cleanup decision. |
| `release-prep/fsm-rest-1.0.0` | 13 ahead / 783 behind; merge base `6c1f52ae4f614a63b1cccc82fc498e4d13667641` | Branch head `fdd94473366b8e419b84a5968de21183f531b643`; historical release candidate, associated PR #4 closed/superseded. All 13 branch-only commits have been individually inspected. Preserve selected accurate architecture/release-gate material; do not merge wholesale. The owner may delete only after confirming no additional historical value. |

## PR #22 — .NET 10 HttpClientFactory dependency

- [PR #22](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/pull/22) remains open; its one-line change has now been reconciled directly onto development in commit `60be26534457cfe7aefa2bc4dcabd93c1b5a6a03`.
- Its unique change is limited to `src/FSM_REST.HttpClientFactory/FSM_REST.HttpClientFactory.csproj`, upgrading `Microsoft.Extensions.Http` from `8.0.1` to `10.0.15`.
- The current development project targets `.NET 10` and now references `10.0.15`.
- The PR branch is 172 commits behind development at this snapshot and is redundant as a source of this dependency change. Do not merge it; retain it only pending a separate PR/branch cleanup decision.
- No package publication is authorized or implied.

## PR #17 — REST textbook and living SVG lessons

- [PR #17](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/pull/17) is open and draft.
- Current head recorded in the PR body: `8359fff44d8c9a66aadd5c4e6fe895fdd4632b38`. A previously verified CI run applies to an older head, not automatically to this head.
- The branch adds four theory chapters, conceptual teaching SVGs, a source-anchor contract diagram/checker, a documentation checklist, and README/theory links.
- Current comparison is 54 commits ahead / 115 behind. Its textbook index, four chapters, conceptual teaching SVGs, source-anchor-checked contract diagram/checker, and README/theory entry points have been selectively ported to development. The remaining checklist/branding verifier still needs reconciliation with current documentation checks; the branch's workflow, README, and ledger changes are not safe to merge wholesale because they predate the current net10/dependency baseline.
- Preserve the educational content; port/reconcile it against current development and run exact-head CI. Keep change-scoped branding claims distinct from repository-wide compliance.
- No merge, branch deletion, tag, deployment, force-push, or NuGet publication is authorized.

## Historical release branch — completed 13-commit audit

Branch head: `fdd94473366b8e419b84a5968de21183f531b643` (`docs: complete REST operation binding XML documentation`). The 13 unique commits were individually fetched and their diffs inspected:

| Commit | Finding / disposition |
|---|---|
| `53b1b538fe8d9c02135b6e78e26af8efc6c253e5` | Promotes package metadata to 1.0.0 and adds an FSM_COS 1.0.0 dependency. Historical version/dependency assumption; do not carry forward. |
| `e24f12b73b266a4c983e6c29e0b599e5ba0be10f` | Adds a manual `publish: true` workflow input and stable dependency validation. Preserve the explicit manual publication gate concept; current workflow remains authoritative. |
| `6ed6c335f1d6a5e6d809eaa6efb905f00a6aee48` | Adds 1.0.0 release posture and diagram, but ties it to FSM_COS 1.0.0 and stale branch assumptions. Preserve only the capability-vs-data explanation. |
| `5492fe0bfaa890e58d8700440f6467d25f8e74c7` | Adds a release contract. Useful checklist and scope boundaries; dependency chain and stable-release claim are obsolete. |
| `3a5cb14f395800948d1d97fd8c89a432d31552f6` | Adds release-frontier SVG; its FSM_COS/FSM_API dependency drawing is outdated. Do not reuse as current architecture. |
| `dd6d545ff74dac25c4bec5386c0cde7a13def0d8` | Removes FSM_COS package dependency from core and updates release notes. Correct architectural direction, already reflected in current development. |
| `fbab47c80072a76fcc94f59d3c93b9159922c99d` | Removes `RestMicroBundle` from core. Correct ownership boundary; current development keeps composition outside core. |
| `cfafa6ddc19a887ab7047d0dc6324b48d1e52ac1` | Removes `RestApiDescriptorExtensions` composition adapter from core. Correct boundary, already reflected in current development. |
| `e373689ba1dfd272fde8e67eba8b1929c84fd91f` | Clarifies REST capability vocabulary vs downstream composition. Preserve this architecture explanation where current docs need it. |
| `b559fab91102228da3a19e5e7d3f81f37f292f16` | Rewrites MicroBundle theory to place composition downstream. Preserve the ownership principle, but current docs already establish it. |
| `e44b2f8f16836c88884b53e0c3ed3d448a689028` | Corrects release dependency contract to make FSM_REST standalone. Preserve the independence principle; release-specific stable claims remain stale. |
| `b60a86e7f8bf736e6d90fea27d22e1957ca16825` | Removes a test that asserted the now-removed core composition adapter. Correctly matches the architectural removal; current tests are authoritative. |
| `fdd94473366b8e419b84a5968de21183f531b643` | Adds XML summary to `RestOperationBinding` constructor. Small documentation improvement; verify current source XML docs before porting (do not duplicate if already present). |

**Audit conclusion:** all 13 unique commits are accounted for. The most important work—removing FSM_COS coupling and moving the adapter out of the REST core—is already the correct architecture in current development. The historical release checklist/manual publication gate is a useful concept, but current `docs/RELEASE_CHECKLIST.md` and current workflows supersede it. The stable 1.0.0 metadata, FSM_COS 1.0.0 dependency, .NET 8 workflow, and old release-frontier visual must not be revived. The branch can now be considered *audited*, but remains an extra live branch for the owner to delete manually after confirming no further historical material is wanted.

## Historical release branch — audited differences

The current comparison reports 13 branch-only commits and 665 commits behind development. The compare endpoint reports these changed paths:

- `.github/workflows/build.yml`: historical workflow targets .NET 8, builds the old solution path, and has a different publication trigger/gate than the current workflow.
- `src/FSM_REST/FSM_REST.csproj`: historical core targets `net8.0` and declares stable package version `1.0.0`; current development targets `net10.0` and is `0.1.0-alpha.5`.
- `src/FSM_REST/RestApiDescriptorExtensions.cs` and `src/FSM_REST/RestMicroBundle.cs`: removed on the historical branch. Do not restore these old composition adapters into core; current development keeps optional composition integration outside the core project.
- `docs/RELEASE_1_0.md` and `docs/assets/release-frontier.svg`: historical 1.0.0 release narrative and visual. Their 1.0.0/stable-prerequisite claims are not current verified facts.
- `README.md`, `docs/MICROBUNDLE.md`, `RestOperationBinding.cs`, and `RestDescriptorTests.cs`: their unique edits/removals were included in the 13-commit audit; no wholesale restoration is warranted.

The active `docs/RELEASE_CHECKLIST.md` preserves the durable release-verification criteria and explicitly records the current package-mode hold: published FSM_API `1.0.13` lacks the `FsmApi` facade used by current development; source integration against FSM_API development succeeds, but package mode fails. It also requires fresh exact-SHA CI and package-artifact inspection. The historical branch's stable 1.0.0 declaration and old workflow must not be treated as release evidence.

**Disposition:** audited, not merged. The branch's useful architecture boundary is already represented in current development; release-gate concepts are superseded by current docs/workflows; its remaining 1.0.0/.NET 8 artifacts are stale. Current comparison is 13 ahead / 686 behind. The owner may delete this extra branch manually after their own confirmation; no deletion was performed.

## Dependency alignment reconciliation

Commit [`60be26534457cfe7aefa2bc4dcabd93c1b5a6a03`](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/commit/60be26534457cfe7aefa2bc4dcabd93c1b5a6a03) updates only `src/FSM_REST.HttpClientFactory/FSM_REST.HttpClientFactory.csproj`, changing `Microsoft.Extensions.Http` from `8.0.1` to `10.0.15`. The project remains `net10.0`, package version remains `0.1.0-alpha.5`, and no REST behavior or package version shape changed. This is a reconciliation commit, not a merge of PR #22. Exact-SHA CI is required before calling the adapter aligned/validated.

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

- [x] Reconcile PR #22's single dependency update (`Microsoft.Extensions.Http` 8.0.1 → 10.0.15) directly onto current development as a one-file commit; exact-SHA CI is now required. The PR branch remains separate and is not merged.
- [x] Port PR #17's textbook index, four modular chapters, four conceptual SVGs, source-anchor diagram/checker, and reader-journey links onto current development; exact-SHA Pages validation, source-anchor check, and UML link validation passed. The remaining documentation checklist/branding verifier is deferred pending reconciliation with current checks.
- [x] Re-query the live branch inventory: five branches remain; only `development` and `master` are policy-compliant.
- [x] Inspect all 13 branch-only commits on `release-prep/fsm-rest-1.0.0`; useful architectural work is already represented in current development, while stable 1.0.0/FSM_COS/.NET 8 material is obsolete. Branch is audited; owner may delete it after their own confirmation.
- [ ] Resolve the FSM_API published-package compatibility gate and obtain fresh exact-SHA package-mode + source-integration success.
- [ ] Keep Pages deployment and NuGet publication behind explicit owner authorization.

**No merge, branch deletion, tag, deployment, force-push, master change, secret setup, or NuGet publication is authorized by this ledger.**

<!-- THE SINGULARITY WORKSHOP FOOTER -->
<p align="center"><img src="https://raw.githubusercontent.com/TrentBest/FSM_API/master/Documentation/Branding/TheSingularityWorkshop.png" alt="The Singularity Workshop avatar" width="200" /></p>
\n
## Verified 3DEP lidar catalogue discovery — 2026-12-27

Actions run [#9](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/52056820957) completed successfully on development SHA `eadeb5b89a34c9a147ba31e38556bc412d53a9ed`. Both TNM and independent Elevation Index jobs passed, including both shared Python test-suite runs. TNM returned six LAZ records for King County 2021 work unit `WA_KingCo_1_2021` whose published bounding boxes intersect the bounded Elliott Bay AOI; the matching 3DEP layer-8 project polygon also intersects it. The index reports QL1, collection 2021-04-01 through 2021-04-24, EPSG:6597 / EPSG:6360 and GEOID18. The six catalogue records total 343,549,631 bytes. Exact record details, bounds, source IDs and URLs are preserved in the run artifacts.

The USGS project and delivery reports identify NAD83 (2011) / Washington State Plane North, NAVD88 (GEOID18), U.S. survey feet, classified LAS 1.4 returns, and 1.5-foot DEM products. This confirms regional source availability, not a selected or validated terrain tile. No LAZ/GeoTIFF was downloaded. Per-tile geometry, LAZ header/WKT, classes, density and checksums remain gates before choosing the first source tile. The 1.5-foot value is DEM ground-sample distance, not point-cloud spacing. See [the Observatory source record](GEOSPATIAL_OBSERVATORY.md#verified-bounded-discovery-result--2026-12-27).

The TNM job initially encountered repeated HTTP 504s, but the bounded request later succeeded on run #9. The independent 3DEP path remains useful corroboration and an alternate discovery route, not a merged or relabelled TNM source. NuGet remains frozen; no package was published. `master` remains untouched; branch inventory and owner-controlled cleanup are unchanged.
