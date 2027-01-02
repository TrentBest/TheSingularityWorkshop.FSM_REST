# Public data → string board → Creator Network

## Purpose

FSM_REST is the acquisition boundary for connecting to public APIs and retrieving their current data. A consuming Workshop experience can combine those results with user-provided records, build an inspectable string board, and expose a curated board or data product through Creator Network.

A string board is an evidence-oriented relationship workspace, not merely a dashboard. It connects source artifacts to people, organizations and departments, cases, interviews, claims, and relationships. Its value comes from making the evidence chain inspectable: who or what is represented, where a statement came from, when it applies, who reviewed it, and what remains uncertain.

This document defines the handoff boundaries. It does not claim that an Epstein-record corpus has already been collected, verified, or published.

## URL-first acquisition

A provider catalogue or formal API specification must not be a prerequisite for starting from a source. A user can provide a URL to a public resource or endpoint. FSM_REST should inspect that exact resource, classify the response, preserve status/header/body observations, discover only bounded and policy-approved links or schema hints, and help define a reusable request recipe even when the publisher has no formal API.

The URL-first path has three distinct modes: direct resource retrieval (including documents and bulk files), described API import (such as OpenAPI), and user-defined endpoint recipes (method, route, parameters, headers, and optional body template). Error responses are diagnostic evidence: for example, method and media-type errors may suggest a correct request shape, while authentication or authorization failures remain boundaries—not invitations to bypass controls.

A user-supplied URL authorizes inspection of that resource only. It does not authorize unrestricted crawling, arbitrary redirects, credential guessing, or non-read operations. Hosts must enforce destination/DNS/IP policy, redirect and response budgets, cancellation, rate limits, and explicit approval for non-GET methods. Recipes contain no secrets; credentials remain host-managed. See [URL-first endpoint discovery](URL_FIRST_ENDPOINT_DISCOVERY.md) for the proposed inspection report, request-recipe contract, safety model, and implementation sequence.

## End-to-end composition

```text
PUBLIC API / PUBLIC RECORD / USER-PROVIDED FILE
                    |
                    v
             Provider catalogue
                    |
                    v
        FSM_REST connection + operation
                    |
                    v
       Bounded retrieval / pagination /
       streaming / cancellation / policy
                    |
                    v
         Host-owned source capture
         - exact source URI and locator
         - retrieval timestamp
         - provider + operation identity
         - response metadata
         - original bytes / content hash
                    |
                    v
       Domain normalization + review
         - source artifact
         - extracted assertion
         - reviewed claim
         - person / organization / case
         - relationship / timeline event
         - redaction / uncertainty annotation
                    |
                    v
          STRING BOARD PROJECTION
          evidence wall + graph + timeline
                    |
                    v
             CREATOR NETWORK
       host / curate / share / version /
       permission / attribution / revoke
```

## Ownership boundaries

| Concern | Owner |
|---|---|
| Provider identity, category, tags, operation descriptions | FSM_REST provider catalogue / provider adapter |
| HTTP request construction and transport | FSM_REST |
| Credentials, destination allow-lists, rate limits, retries, caching, quotas | Consuming host policy |
| Large downloads and durable original-artifact storage | Host acquisition/artifact subsystem |
| Source identity, exact locators, content hashes, retrieval history | Source-capture layer |
| Entity resolution, extraction, assertions, claims, corroboration, contradiction review | Domain / string-board layer |
| Board layout, evidence wall, graph, timeline, filters | Experience / GUI / Renderer / Visualize |
| Packaging, creator identity, hosting, distribution, access control | Creator Network |

FSM_REST returns transport observations. It must not silently turn a response into a factual claim, infer a person's identity, decide that two records refer to the same person, or assign responsibility. The consuming domain owns those decisions and records the method and review status.

## Evidence model principles

The board should preserve separate, linkable concepts rather than flattening them into one record:

- **Source artifact** — the original document, API record, dataset row, recording, or user-supplied file. Preserve its publisher, source URI, exact locator, retrieval time, content type, and content hash where available.
- **Extracted assertion** — a passage or field extracted from a source. Keep its exact page/paragraph/record locator and extraction method.
- **Claim** — a proposition that a reviewer has chosen to track. It must link to one or more assertions and show its review state.
- **Entity** — a person, organization, department, office, case, or other named subject. Identity matches should carry confidence and review status; similar names are not sufficient proof of identity.
- **Relationship / event** — a dated, typed connection between entities, backed by source assertions. A relationship is not automatically evidence of wrongdoing or responsibility.
- **Annotation** — redaction, uncertainty, contradiction, correction, context, or reviewer note. Preserve visible redaction boundaries; never reconstruct hidden content.

The board should visually distinguish at least: source, extracted assertion, reviewed claim, corroborated claim, disputed claim, and unresolved question. Every edge that matters should be traceable back to its supporting source locator(s).

## Public-record pilot: Epstein-related records

Epstein-related public records are a candidate pilot corpus for exercising this model, not a pre-verified dataset or an assertion about any named person. First identify authoritative source collections and their actual access mechanisms. Some material may be available through APIs; other material may be published as searchable web pages, bulk downloads, court documents, or scanned files. Do not assume that every public-record source offers a REST API.

For each source collection, record its publisher, collection title, publication/update date, access method, terms or reuse restrictions, known coverage, and known omissions. Provider profile status (`Unverified`, `Verified`, `CommunityContributed`, `Experimental`, or `Unavailable`) and authentication requirements should be explicit; `Verified` describes profile/source review, not factual validation of the records. Capture the original artifacts before extraction. Preserve redactions exactly as published and make the source's own redaction visible in the board. Do not infer guilt, participation, or responsibility from mere appearance in a document, contact list, travel record, or relationship graph. Distinguish allegations, testimony, official findings, denials, and independently corroborated facts.

### Initial source inventory (candidate sources, not yet integrated)

- [DOJ Epstein Library](https://www.justice.gov/epstein) and its [DOJ Disclosures](https://www.justice.gov/epstein/doj-disclosures): official document-library pages containing multiple disclosure datasets, court-record collections, FBI investigative-holdings records, and FOIA material. Treat this first as a document-library/bulk-file acquisition source; no supported public REST API has yet been verified for this library. Its search page warns that handwriting and other formats may not be reliably searchable.
- [House Committee on Oversight disclosures](https://oversight.house.gov/): linked from the DOJ library as a separate publisher collection. Preserve publisher identity and collection provenance rather than merging it indistinguishably with DOJ records.
- [CourtListener / RECAP](https://www.courtlistener.com/recap/): a potential supplementary source for federal docket and filing metadata/documents. It is a third-party archive, not an official DOJ feed; verify its API authentication, coverage, rate limits, terms, and exact document provenance before adding a provider profile.
- [Data.gov Catalog API](https://resources.data.gov/catalog-api/): a general discovery API for finding public datasets across agencies, not an Epstein-record source. Its current API documentation describes an API key through api.data.gov.

The DOJ library warns that, despite review and redaction efforts, inadvertently published non-public personally identifiable or other sensitive information may remain. It also describes the legal bases for some court-record redactions and notes that its search may miss handwritten or otherwise difficult-to-index material. Therefore, preserve published redaction markers, do not attempt to infer hidden identities, and quarantine any apparent accidentally disclosed victim/private-person identifying information from board views and Creator Network publication. Treat this as a source-safety requirement, not merely a UI preference.

No corpus should be labelled complete or verified merely because its records are publicly accessible. The board should show gaps, conflicts, missing context, and review state as first-class information.

## Retrieval and publication requirements

1. **Read-only by default.** Initial public-data connectors should retrieve and inspect. They must not submit forms, modify remote records, or trigger consequential actions.
2. **Explicit source allow-list.** The host validates the destination and redirect chain, including DNS/IP policy. Catalogue membership is not permission to contact a host.
3. **Bounded retrieval.** Enforce timeouts, cancellation, page/record limits, response-size limits, and provider rate limits. Large PDFs, scans, archives, rasters, and other binary content go through a bounded streaming/artifact path rather than unbounded string-body buffering.
4. **Repeatable capture.** Record provider and operation identity, source URI/locator, retrieval time, response metadata, pagination/cursor context, and content hash when available. Retain original bytes according to host retention policy.
5. **No credential leakage.** Secrets remain in host-owned credential services, never in provider catalogue records, MicroBundles, board exports, or logs.
6. **Provenance-preserving normalization.** Every normalized entity, event, assertion, and claim must retain links to the original source and locator. Corrections append review history rather than silently overwriting the source.
7. **Human review for sensitive assertions.** Entity matching, allegation classification, responsibility, and claim status require explicit review policy. Automated extraction is labelled as extraction, not verification.
8. **Publication is a separate decision.** Creator Network receives a versioned board package or a host-backed view with provenance, attribution, access policy, and takedown/revocation behavior. Do not publish private user uploads or sensitive derived material by default.

## Creator Network handoff

The reusable creator package should describe the board experience and its capabilities, not bundle a copied remote dataset by default. It can include:

- board schema and supported node/edge types;
- provider and operation recipes, without secrets;
- normalization and extraction version identifiers;
- board layout, filters, graph and timeline views;
- source attribution and citation rendering rules;
- required host permissions and data-retention expectations;
- versioned snapshots or references to host-managed artifacts.

At runtime, a Creator Network host supplies the permitted credentials, network policy, storage, and user access rules. A board can be distributed as a curated static snapshot, a host-backed live view, or a hybrid; each mode must display its update time and provenance. The creator package must not imply that the host has access to a provider or dataset unless the host has configured it.

## FSM_REST implementation path

The existing provider catalogue and OpenAPI/descriptor connection workflow are the correct foundation. The next implementation increments should be:

1. Complete descriptor-driven parameter entry and execution through the existing GUI adapter and host-supplied FSM state resolver.
2. Define explicit pagination and continuation metadata at the provider-adapter boundary; do not hide provider-specific cursor semantics inside generic HTTP transport.
3. Complete bounded streaming/artifact handoff for binary and large responses.
4. Add a second real, read-only public-data provider only after its source, endpoint, access terms, and response shape are verified.
5. Provide a deterministic end-to-end fixture proving provider selection → connection → operation inputs → retrieval → source-capture handoff.
6. Keep evidence normalization, string-board graph semantics, and Creator Network publication in their owning repositories. Integrate through stable contracts rather than making FSM_REST depend on those repositories.

## Current implementation boundary

At the current development checkpoint, FSM_REST has a searchable provider catalogue, an OpenAPI JSON import path, a descriptor-backed USGS TNM sample, neutral operation/parameter/response descriptors, and GUI mappings that can resolve inputs from host-owned state paths. The catalogue picker can inspect providers and list imported operations. It is not yet a general public-data harvesting platform, evidence database, pagination engine, binary artifact store, string-board implementation, or Creator Network publisher.
