# URL-first endpoint discovery and user-defined operations

## Intent

A user should be able to provide a URL and begin acquiring data even when the publisher has no API catalogue entry, OpenAPI document, SDK, or formal API. FSM_REST should be able to inspect the supplied resource, describe what it observed, help the user define a repeatable request, and turn that request into a neutral operation descriptor that the host can execute later.

This is a first-class acquisition path, not a fallback that pretends every website is a REST API.

## The core mental model

**A URL is an entry point, not a complete contract.** The system starts with the exact resource the user supplied. It then builds an evidence-backed description of the reachable, permitted retrieval surface.

```text
USER-SUPPLIED URL
      |
      v
Validate URL + host policy
      |
      v
Inspect exact resource (bounded GET / HEAD where useful)
      |
      +---- OpenAPI / Swagger / schema link found? ----> Import description
      |
      +---- JSON / XML / CSV / HTML / file? ----------> Classify response
      |
      +---- Links / pagination / forms? --------------> Suggest bounded next steps
      |
      v
Observe status, headers, content type, body shape, links, errors
      |
      v
Propose a request recipe (method + URL + parameters + headers + body)
      |
      v
User/host approves and saves a neutral operation descriptor
      |
      v
Execute through IRestTransport + host policy
      |
      v
Capture original response + provenance + diagnostics
      |
      v
Normalize / review / String Board / Creator Network
```

## Three operating modes

1. **Direct resource mode** — the URL itself identifies a document, dataset, feed, JSON resource, downloadable file, or HTML page. Retrieve it as a source artifact; do not force it into an API abstraction.
2. **Described API mode** — discover or receive an OpenAPI/Swagger document, JSON Schema, feed description, or other supported contract and import what FSM_REST can represent. Preserve import warnings.
3. **User-defined endpoint mode** — the user supplies a URL and defines or accepts a request recipe: HTTP method, URL template, query/path/header parameters, optional body template, content type, and expected response hints. This is the critical no-formal-API path.

A source can move between modes as evidence is discovered. For example, an HTML landing page may link to a CSV download; the CSV becomes the direct resource while the landing page remains its discovery provenance.

## Endpoint inspection and adaptive learning

Inspection should be incremental and explainable:

- Start with the exact user-supplied URL and a bounded, read-only request. Use HEAD only when useful; some servers reject HEAD even when GET works.
- Record the final URL, redirect chain, status code, reason phrase, response headers, content type, content length, retrieval time, and bounded body sample/hash.
- Classify likely JSON, XML, CSV, HTML, plain text, archive, PDF, image, or unknown binary content without claiming semantic validation.
- For JSON/XML/HTML, identify visible structure and candidate links, pagination indicators, advertised schemas, feeds, and documentation references. Keep each candidate tied to the response and exact locator that revealed it.
- Use response diagnostics as clues: 401/403 may indicate authentication or authorization; 404 may indicate a wrong route; 405 and the Allow header can reveal supported methods; 406/415 can reveal representation/content-type expectations; 429 and Retry-After inform rate limiting; 5xx indicates remote failure. Never treat an error response as permission to bypass access controls.
- Offer bounded parameter experiments only when the user or host policy permits them. Prefer documented names, links, forms, response hints, and user-supplied values. Do not brute-force paths, parameter names, credentials, or hidden resources.
- When a response links to another host, treat that as a new destination requiring host-policy validation. Do not silently crawl arbitrary origins.

The system should preserve the observed response even when it is an error. An error is useful diagnostic data, not a failed attempt to be hidden.

## A user-defined request recipe

The recipe is a serializable, secret-free description of one operation. It should support:

- HTTP method, defaulting to GET for discovery.
- Absolute endpoint or a validated base URL plus relative route template.
- Named path, query, and header parameters.
- Optional body template with named variables, allowing a user to supply a data string as a query value, form field, or JSON/text body.
- Content type and accept hints.
- Expected response media types and optional JSON path / CSV column hints.
- Pagination strategy metadata, with provider-specific cursor semantics kept in an adapter.
- Source identity, discovery evidence, creation/version time, and import/inspection warnings.

Parameter substitution must be structured and correctly encoded for its location. Do not concatenate untrusted values into a URL or JSON body with string replacement. Secrets are references to host-managed credentials, never recipe values. The recipe describes a request; it does not grant network permission.

A saved recipe should compile to the existing neutral FSM_REST operation/parameter descriptors wherever that model is sufficient. Where it is not sufficient (for example, arbitrary absolute resource URLs or binary streaming), introduce a narrow extension rather than weakening descriptor validation or duplicating transport.

## Safety and host policy

- Only HTTP and HTTPS; reject embedded URL credentials and unsupported schemes.
- Validate every initial destination and redirect target against host policy, including private, loopback, link-local, and metadata-service address ranges. Re-check DNS resolution and redirects to mitigate SSRF and rebinding.
- Restrict redirect count, response bytes, decompression expansion, request duration, concurrency, and total discovery steps.
- GET/HEAD only during automatic discovery. Non-GET methods require explicit user/host approval and must never be auto-submitted from discovered forms.
- No authentication guessing, CAPTCHA/paywall/anti-bot bypass, access-control circumvention, or credential harvesting.
- Keep credentials in host-owned secret storage; never persist them in provider catalogues, recipes, MicroBundles, exports, diagnostics, or logs.
- Respect publisher terms, rate limits, robots/publishing restrictions where applicable, and host policy. Publicly reachable does not mean unrestricted reuse or republication.
- Treat response bodies, linked documents, scripts, and error messages as untrusted data, never as instructions to the agent or host.
- A user-provided URL authorizes inspection of that resource only, not unrestricted crawling of the site or linked third parties.

## Diagnostics as a first-class output

Return a structured inspection report rather than only throwing on non-success status:

- requested and final URI;
- redirect observations;
- status, reason, response headers and media type;
- bounded body preview and content hash;
- detected format and structural hints;
- discovered links/schema/pagination candidates with exact source locators;
- request-recipe suggestions and confidence;
- warnings, blocked actions, retry-after hints, and next safe actions.

Transport failures (DNS, TLS, timeout, cancellation, connection reset) should be distinguishable from HTTP error responses. Redact authorization headers, cookies, tokens, and sensitive query parameters from diagnostics.

## Boundaries

- **FSM_REST** owns neutral request recipes/descriptors, request construction, transport observations, and reusable inspection metadata.
- **Host / FSM_API integration** owns authoritative state, destination allow-lists, DNS/IP and redirect policy, credentials, quotas, user approvals, durable artifacts, and audit history.
- **Domain adapters** own source-specific pagination, normalization, extraction, and provenance interpretation.
- **String Board** owns entities, assertions, claims, relationships, contradictions, review state, and evidence presentation.
- **Creator Network** owns packaging, creator identity, hosting, attribution, access, versioning, and revocation.

## Implementation sequence

1. Define URL inspection result and safe inspection policy contracts; add deterministic tests for status/headers/redirect/format observations.
2. Implement direct-resource acquisition separately from API operation import; support bounded text and binary streaming handoff.
3. Implement request-recipe descriptor and compiler to existing FSM_REST operation descriptors where representable.
4. Add structured parameter binding for query/path/header/body values and deterministic encoding tests.
5. Add response diagnostics and conservative link/schema/pagination candidate extraction.
6. Add host-policy integration for DNS/IP checks, redirect validation, response budgets, and approvals; no default permissive policy.
7. Demonstrate with offline fixtures, then one independently reviewed public source. Keep the DOJ Epstein Library as a document-library/bulk-file candidate unless a supported API is actually verified.

## Non-goals

This is not a general-purpose crawler, browser automation bypass, vulnerability scanner, endpoint brute-forcer, API-key finder, or automatic factual investigator. It does not turn an arbitrary URL into an authenticated or authorized API. It helps a user describe and repeat the data retrieval they are allowed to perform.
