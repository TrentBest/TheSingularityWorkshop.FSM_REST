# FSM_REST Domain

## Domain statement

**FSM_REST models REST capabilities and separates their reusable description from the runtime act of making a request.** It provides a neutral vocabulary for describing an API and its operations, binding invocation values, constructing requests, and crossing a replaceable transport boundary.

## Naming and FSM_API relationship

The `FSM_` prefix is an architectural declaration: this package directly consumes **FSM_API**. FSM_REST therefore owns the REST-specific expression of state-machine behavior—an opt-in, FSM_API-governed lifecycle for each REST exchange—rather than merely using FSM terminology in documentation. The core dependency is direct and intentional; the optional OpenAPI, GUI, HttpClientFactory, and FSM_COS adapters remain separate boundaries.

The FSM-backed execution path must preserve REST semantics: request construction is not network execution; a received HTTP non-success status is still a completed transport exchange; transport exceptions and cancellation are distinct terminal outcomes. FSM_API owns state-machine mechanics, FSM_REST owns the REST lifecycle mapping, and higher-level workflow sequencing remains with FSM_Execution or the consuming host. See [FSM_API Integration Assessment](FSM_API_INTEGRATION_ASSESSMENT.md) and [issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23).

The package is a capability substrate. It is not itself a REST service, API-description parser, service registry, GUI, or domain-specific client.

For the implementation inventory and prioritized missing work, see the [Domain Gap Assessment](DOMAIN_GAP_ASSESSMENT.md). That assessment distinguishes existing behavior from unimplemented or unverified capability; neither document implies full REST/OpenAPI conformance.

## Core concepts

| Concept | Meaning | Implementation |
|---|---|---|
| API capability | A named/versioned collection of operations | `RestApiDescriptor` |
| Operation capability | Method, relative path, stable identity, documentation, parameters, request-body and response metadata | `RestOperationDescriptor` |
| Parameter metadata | Declared parameter name, location, requiredness and descriptive type information | `RestParameterDescriptor` |
| Invocation binding | Runtime values for one use of a reusable operation | `RestOperationBinding` |
| Request | One concrete outbound operation request | `RestRequest` |
| Request construction | Binds values and validates supported parameter locations while composing URI, headers and optional body | `RestRequestFactory` |
| Transport contract | Asynchronous send boundary with cancellation | `IRestTransport` |
| HTTP adapter | Maps the neutral request/response contract to `HttpClient` | `HttpClientRestTransport` |
| Response | Observed status, headers and body returned by transport | `RestResponse` |
| FSM_API lifecycle adapter | Opt-in FSM-governed transport lifecycle; context and handle remain internal today | `RestFsmExecutor` |
| FSM_COS integration | Carries a REST API descriptor as an ecosystem MicroBundle | `src/FSM_REST.COS/RestMicroBundle.cs` |
| OpenAPI provider extension | Imports a supported OpenAPI 3.x JSON subset; deliberately outside core | `src/FSM_REST.OpenApi/` |

## Domain boundaries

### Owned by FSM_REST

- Neutral API and operation descriptors.
- Runtime operation binding, separate from reusable descriptor data.
- Request construction from an absolute base URI and runtime inputs.
- A transport abstraction and an `HttpClient` adapter.
- A response envelope that does not interpret domain payloads.
- The opt-in mapping of REST transport lifecycle into FSM_API.

### Explicitly outside the domain

- Parsing OpenAPI, YAML, or any other external description format in the core. The optional `TheSingularityWorkshop.FSM_Rest.OpenApi` package imports a limited OpenAPI 3.x JSON subset.
- Resolving format-specific references or generating clients.
- Defining concrete business APIs, domain entities, or remote service behavior.
- Authentication policy, credential discovery, retries, caching, rate limiting, and service discovery.
- Interpreting response bodies into domain objects.
- Rendering controls or choosing GUI, workflow, or experience semantics.
- Hosting an API server. The root host project is a non-packable experimental harness, not the published library.
- Owning state-machine mechanics or higher-level workflow sequencing; those remain with FSM_API and FSM_Execution/the consuming host respectively.

These exclusions are architectural boundaries, not claims that those concerns are unimportant. They belong in adapters, domain MicroBundles, or host policy so the substrate stays composable.

## Supported request semantics and limits

The request factory accepts runtime values as strings. It percent-encodes scalar path and query values, places declared header values in request headers, and encodes cookie values into a Cookie header. A required parameter with no non-empty value is rejected. The factory does not implement the full OpenAPI serialization matrix for arrays, objects, style, or explode; parameter Type and Format are descriptive hints, not runtime serializers.

Request-body and response schema fields are descriptive metadata only. The core passes an optional request body to the transport and returns the observed response body as text; it does not validate schemas or deserialize domain objects. Consumers translating richer protocol descriptions must preserve or explicitly reject semantics the neutral model cannot represent.

## Package boundaries

- **Published core library:** `src/FSM_REST/FSM_REST.csproj`, package ID `TheSingularityWorkshop.FSM_Rest`.
- **Optional FSM_COS adapter:** `src/FSM_REST.COS/FSM_REST.COS.csproj`, which depends on the REST model and MicroBundle abstractions to expose `RestMicroBundle`.
- **Optional OpenAPI extension:** `src/FSM_REST.OpenApi/FSM_REST.OpenApi.csproj`, which depends on core and owns OpenAPI-specific import/connection behavior.
- **Experimental host:** root `TheSingularityWorkshop.FSM_REST.csproj`; `IsPackable=false`. It must not be mistaken for the NuGet library.
- **Tests:** `tests/FSM_REST.Tests`.

## Domain invariants

1. A descriptor is reusable capability metadata; a binding represents one invocation.
2. Request construction does not send network traffic.
3. A transport sends a request and reports a response; it does not decide what the payload means.
4. HTTP is an adapter behind `IRestTransport`, not the definition of the abstraction.
5. Description-format-specific semantics remain with the provider/adapter that translates them.
6. FSM_API is a direct core dependency for the opt-in REST lifecycle; FSM_REST does not duplicate the FSM engine.
7. FSM_COS, GUI, OpenAPI, serialization, and experience concerns remain outside the core REST model and are not core dependencies.

## Typical flow

```text
External API description / authored capability
                    |
                    v
             provider adapter
                    |
                    v
             RestApiDescriptor
                    |
                    v
          RestOperationDescriptor
                    |
            bind runtime values
                    v
            RestOperationBinding
                    |
                    v
             RestRequestFactory
                    |
                    v
                RestRequest
                    |
                    v
               IRestTransport
                    |
                    v
               RestResponse
                    |
                    v
       downstream interpretation / experience
```

See [Theory](THEORY.md), [Reflection](REFLECTION.md), and [MicroBundle integration](MICROBUNDLE.md) for the reasoning and detailed flow.
