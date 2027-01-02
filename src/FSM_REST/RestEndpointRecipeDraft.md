# Endpoint recipe drafts

`RestEndpointRecipeDraft` turns one completed GET/HEAD inspection into a conservative starting point for a reusable `RestEndpointRecipe`.

The draft retains only the origin, escaped route, observed method, status, and resource-kind hint. It deliberately does not copy response previews, response headers, fragments, query values, cookies, authorization data, or credentials. Query parameter names are exposed as review hints only; they are not silently converted into recipe parameters. A user or domain adapter must explicitly define parameter names, locations, requiredness, and types.

The resource kind and status are observations, not proof of an API contract or schema. A failed HTTP response can still produce a draft for review, but the caller must decide whether it is useful. Only GET and HEAD observations are accepted. The draft does not send requests.

For an origin-root URL with no route, `CreateRecipe` refuses to invent a route. Define the intended route explicitly before creating a recipe. Non-GET/HEAD methods require a separately authored recipe and host approval.

The host remains responsible for destination authorization, credentials, quotas, auditing, and execution approval. Never place secrets in recipe metadata or exportable drafts.
