# URL Endpoint Inspection

RestEndpointInspector is the first executable URL-first acquisition slice. It accepts one explicitly supplied absolute HTTP(S) URI and performs one read-only request (GET by default, or HEAD). It does not require a provider catalogue entry or OpenAPI document.

## Host authorization is mandatory

The host must supply an IRestEndpointAccessPolicy. There is deliberately no allow-all default. The host implementation owns destination allow-lists, DNS/IP validation, tenant authorization, request quotas, and redirect policy. The inspector rejects embedded URI credentials and does not follow links or discover additional URLs.

A policy implementation must not treat a user-supplied hostname as sufficient SSRF protection. Resolve and validate destination addresses at connection time, reject loopback/private/link-local/reserved and cloud metadata destinations unless explicitly authorized by the host, and revalidate every redirect target. Configure the underlying HTTP handler so redirects cannot silently bypass that policy.

## Results and diagnostics

RestEndpointInspectionResult preserves the requested URI, method, observation timestamp, HTTP status/reason, response headers, content type/length, resource classification, a bounded text preview, and safe diagnostic hints. Non-2xx responses remain observations rather than being thrown away. Transport failures are distinguished from HTTP responses and expose only the exception type, not potentially sensitive exception messages. Response headers are restricted to an explicit safe allowlist; cookies, authentication challenges, and arbitrary custom headers are not copied into the observation. Known credential-bearing query parameters (for example, api_key, access_token, token, and signature) are redacted in the recorded URI while the original URI is used for the single authorized request. Fragments are omitted from the recorded URI. Cancellation is propagated.

Diagnostics for 401/403/404/405/406/415/429 and 5xx responses are advisory. In particular, a 401/403 is not permission to guess credentials or bypass controls, and a 429 is a direction to respect server retry guidance.

## Response-size boundary

The inspector defaults to a 65,536-byte response-body limit and a 4,096-character display preview. When the supplied transport implements IRestBoundedResponseTransport, the inspector requests that byte limit before the body is materialized, and the transport stops after at most one additional detection byte. The result distinguishes ResponseBodyTruncated from character-only preview truncation and records whether the transport actually applied a byte limit.

A custom transport that implements only IRestTransport remains supported for compatibility, but the inspector cannot claim a hard body-read limit for it; ResponseBodyByteLimitApplied is false. Hosts requiring strict limits should supply a bounded transport. The HTTP client adapter implements the bounded capability. This application-level bound does not replace host controls for decompression, connection timeouts, concurrency, or network bandwidth.

## Current boundaries

The inspector classifies media types but does not parse or execute remote content. JSON, XML, HTML, CSV, PDF, and binary resources remain resources until a user or domain adapter defines what to do with them. A successful inspection can seed a conservative RestEndpointRecipeDraft; see [Endpoint recipe drafts](RestEndpointRecipeDraft.md). The draft retains the observed origin and route, treats query names as review hints only, and never promotes query values or remote previews into recipe metadata.

## Example

~~~csharp
var inspector = new RestEndpointInspector(
    hostTransport,
    hostAccessPolicy,
    maximumPreviewCharacters: 4096,
    maximumResponseBytes: 65_536);
var observation = await inspector.InspectAsync(
    new Uri("https://data.example.gov/catalog.json"),
    cancellationToken: cancellationToken);

if (observation.IsSuccessStatusCode && !observation.ResponseBodyTruncated)
{
    // Present the bounded preview and metadata for user review.
    // Do not treat the remote body as executable instructions.
}
~~~
