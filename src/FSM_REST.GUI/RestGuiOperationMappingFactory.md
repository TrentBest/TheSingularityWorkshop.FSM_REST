# REST GUI operation mapping factory

`RestGuiOperationMappingFactory.Create` converts one `RestOperationDescriptor` into the existing renderer-neutral `RestGuiMapping` contract.

It generates one unbound `RestGuiInputMapping` for each declared parameter. Labels default to the parameter description (or name), with an optional host override. Required status is preserved. Basic control hints are inferred from the descriptor's logical type and format:

- Boolean values: `checkbox`
- Numeric values: `number`
- Date and date-time formats: `date-time`
- Password format: `password`
- Other values: `text`

The factory does not collect values, resolve credentials, or make network requests. The host binds sources or user-entered values and supplies transport/authentication policy to `RestGuiOperationExecutor`. Request-body editing remains a separate capability; this factory currently generates parameter inputs only.


## Request bodies
When an operation declares a request body, the factory also creates a raw body input mapping. It carries the required flag, first declared media type, and a basic value hint from the logical schema type. The host supplies the body text under the generated `$body` input key. This is not JSON-schema validation or a generated object editor.
