# URL Endpoint Inspection

`RestEndpointInspector` is the first executable URL-first acquisition slice. It accepts one explicitly supplied absolute HTTP(S) URI and performs one read-only request (`GET` by default, or `HEAD`). It does not require a provider catalogue entry or OpenAPI document.

## Host authorization is mandatory

The host must supply an `IRestEndpointAccessPolicy`. There is deliberately no allow-all default. The host implementation owns destination allow-lists, DNS/IP validation, tenant authorization, request quotas, and redirect policy. The inspector rejects embedded URI credentials and does not follow links or discover additional URLs.

A policy implementation must not treat a user-supplied hostname as sufficient SSRF protection. Resolve and validate destination addresses at connection time, reject loopback/private/link-local/reserved and cloud metadata destinations unless explicitly authorized by the host, and revalidate every redirect target. Configure the underlying HTTP handler so redirects cannot silently bypass that policy.

## Results and diagnostics

`RestEndpointInspectionResult` preserves the requested URI, method, observation timestamp, HTTP status/reason, response headers, content type/length, resource classification, a bounded text preview, and safe diagnostic hints. Non-2xx responses remain observations rather than being thrown away. Transport failures are distinguished from HTTP responses and expose only the exception type, not potentially sensitive exception messages. Response headers are restricted to an explicit safe allowlist; cookies, authentication challenges, and arbitrary custom headers are not copied into the observation. Known credential-bearing query parameters (for example, `api_key`, `access_token`, `token`, and `signature`) are redacted in the recorded URI while the original URI is used for the single authorized request. Fragments are omitted from the recorded URI. Cancellation is propagated.

Diagnostics for 401/403/404/405/406/415/429 and 5xx responses are advisory. In particular, a 401/403 is not permission to guess credentials or bypass controls, and a 429 is a direction to respect server retry guidance.

## Current boundary

The preview limit is applied after the injected `IRestTransport` returns its `RestResponse`. The existing `HttpClientRestTransport` materializes the complete response body as a string, so this first slice does **not** claim to bound network response bytes or memory use. Hosts must currently enforce response-size limits at their transport/proxy boundary. A streaming, byte-limited transport and artifact-capture contract are follow-on work.

The inspector classifies media types but does not parse or execute remote content. JSON, XML, HTML, CSV, PDF, and binary resources remain resources until a user or domain adapter defines what to do with them. A successful inspection can seed a conservative `RestEndpointRecipeDraft`; see [Endpoint recipe drafts](RestEndpointRecipeDraft.md). The draft retains the observed origin and route, treats query names as review hints only, and never promotes query values or remote previews into recipe metadata.

## Example

```csharp
var inspector = new RestEndpointInspector(hostTransport, hostAccessPolicy);
var observation = await inspector.InspectAsync(
    new Uri("https://data.example.gov/catalog.json"),
    cancellationToken: cancellationToken);

if (observation.IsSuccessStatusCode)
{
    // Present the bounded preview and metadata for user review.
    // Do not treat the remote body as executable instructions.
}
```
