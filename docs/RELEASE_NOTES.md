# FSM_REST Release Notes

**Owner / Workshop moniker:** @TrentBest  
**Status:** Pre-release candidate documentation. Packages are being brought to ready-and-held status; this is not publication approval.

## Current candidate package set

| Package | Candidate version | Target | Role |
|---|---:|---|---|
| `TheSingularityWorkshop.FSM_Rest` | `0.1.0-alpha.5` | .NET 10 | Neutral REST capability descriptors, parameter binding, request construction, transport abstraction, response capture, and opt-in FSM_API lifecycle. |
| `TheSingularityWorkshop.FSM_Rest.HttpClientFactory` | `0.1.0-alpha.5` | .NET 10 | Optional named-client and dependency-injection integration using Microsoft.Extensions.Http. |
| `TheSingularityWorkshop.FSM_Rest.OpenApi` | `0.1.0-alpha.1` | .NET 10 | Optional OpenAPI 3.x JSON subset importer and definition-URL connection adapter. |
| `TheSingularityWorkshop.FSM_Rest.COS` | `0.1.0-alpha.1` | .NET 10 | Optional FSM_COS/MicroBundleDomain integration for reusable REST capability descriptors. |

`src/FSM_REST.GUI` is an additional non-packable project adapter over GUI.Core. It is not one of the four NuGet artifacts produced by the package workflow.

These are prerelease versions. Treat APIs and package contracts as subject to change before a stable release. Package-ready means verified and held for downstream source-integration and compatibility review; it does **not** mean publish immediately.

## Core alpha 5

- Adds a direct dependency on `TheSingularityWorkshop.FSM_API` and an opt-in FSM-governed REST transport lifecycle.
- In ordinary package mode, the core project currently references the published FSM_API package version `1.0.13`.
- In repository-source integration mode (`WorkshopUseRepositorySources=true`), the core project references the sibling FSM_API development project instead of the published package.
- Keeps the core package independent of FSM_COS, GUI frameworks, and protocol-description importers.
- Provides descriptors for APIs and operations, string-valued operation binding, request construction, an `IRestTransport` boundary, an `HttpClient` adapter, and response capture/deserialization.
- Defines parameter presence explicitly: missing and `null` values are absent; explicit empty query/header/cookie values are preserved where representable; empty path values fail. Query plus signs are percent-encoded as `%2B`, and duplicate/ambiguous parameter names are rejected.

## Optional companion projects

- **HttpClientFactory alpha 5:** separate package for named `IHttpClientFactory` clients and DI registration. Core itself does not depend on Microsoft.Extensions.Http.
- **OpenAPI alpha 1:** provides an initial OpenAPI 3.x JSON subset importer and a definition-URL connection adapter. It is not a complete OpenAPI implementation.
- **COS alpha 1:** provides the optional adapter for representing REST capability metadata as FSM_COS MicroBundle content. It depends on core and MicroBundleDomain.
- **GUI adapter:** `src/FSM_REST.GUI` maps REST operation metadata to GUI.Core node models. It is currently a non-packable project, not a published companion package.

## Compatibility and dependency boundaries

- All four packable projects currently target **.NET 10.0**.
- Core package mode currently references FSM_API `1.0.13`; source-integration mode uses FSM_API `development`. These are distinct verification paths and must not be conflated.
- Core must not acquire a MicroBundleDomain or FSM_COS dependency.
- OpenAPI import, FSM_COS composition, GUI node mapping, and IHttpClientFactory integration remain outside the neutral core.
- The optional HttpClientFactory project references Microsoft.Extensions.Http `8.0.1`; validate the actual resolved dependency graph when preparing a package candidate.

## Known limitations

This candidate is a REST capability and transport substrate, not a complete general-purpose REST integration layer. In particular:

- Operation parameters are currently represented as scalar strings; repeated query values, arrays/objects, and OpenAPI style/explode semantics are not fully implemented. The core rejects duplicate/ambiguous parameter names, and the OpenAPI importer emits fidelity warnings for explicit style/explode and array/object parameters.
- The OpenAPI importer supports an initial JSON subset and supported local component references. It is not full OpenAPI conformance; external references, server-variable substitution, full schema composition/validation, and several protocol features remain unsupported.
- Authentication, credential discovery, retries, caching, rate limiting, service discovery, and authorization policy belong to the host or separate optional adapters.
- Responses are captured as body text with convenience JSON deserialization. Schema validation, standardized domain-error mapping, and a general streaming/binary response contract are not provided.
- The FSM-backed executor currently records an internal per-invocation lifecycle; it does not yet expose a consumer-observable lifecycle handle or observer contract.
- The current package-mode build is not compatible with the new FSM_API `FsmApi` facade in FSM_API development while the published `1.0.13` package remains older. See [FSM_API Integration Assessment](FSM_API_INTEGRATION_ASSESSMENT.md).

## Upgrade guidance

- For consumers using the core API, reference `TheSingularityWorkshop.FSM_Rest` and provide an `IRestTransport` implementation or use `HttpClientRestTransport`.
- Add `TheSingularityWorkshop.FSM_Rest.HttpClientFactory` only when the host uses named `IHttpClientFactory` clients and DI registration.
- Add `TheSingularityWorkshop.FSM_Rest.OpenApi` only when importing the supported OpenAPI JSON subset.
- Add `TheSingularityWorkshop.FSM_Rest.COS` only when integrating REST capability metadata with FSM_COS/MicroBundleDomain.
- Configure authentication, authorization, timeout, retry, and error-handling policy in the host. Review the consuming guide and re-run integration tests when upgrading between alpha versions.
- Consumers targeting .NET 8 cannot directly consume these .NET 10 packages without changing target-framework compatibility; do not describe the current packages as net8-compatible.

## Current verification snapshot (2026-12-03)

At FSM_REST development commit `f8b756e6d108905b67fb95a8a3575461880c9ab3`:

- Package workflow run [#627 / 47012354219](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47012354219): source-integration passed, including restore, build, and tests against FSM_API development and MicroBundleDomain development.
- The separate package-mode `build-and-test` job failed during compilation because the published FSM_API `1.0.13` package does not contain `TheSingularityWorkshop.FSM_API.FsmApi`, now used by the source integration.
- NuGet publication was skipped. The package set is not currently release-ready and remains held pending upstream FSM_API package compatibility and coordinated downstream verification.
- This snapshot is exact-SHA evidence for the run above, not a claim about later commits.

## Release evidence and publication

This note is descriptive, not release approval. A fresh successful exact-SHA run must cover both package mode and source-integration mode, and package artifacts must be inspected against that same SHA. Downstream consumers must have an opportunity to build and test against coordinated source before packages are published in dependency order. Publishing to NuGet requires explicit release-owner approval and a separate authorized publish action.
