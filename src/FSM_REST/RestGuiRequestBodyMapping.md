# RestGuiRequestBodyMapping

**Purpose:** Describe the single raw request-body input exposed by a GUI mapping.

The mapping identifies either the key used in the host's user-input dictionary or an optional host-owned application-state source path, a renderer-neutral value hint, the selected media type, and whether the body is required. When a source path is supplied it takes precedence over user input, matching parameter input mappings. The body remains a string at this boundary; hosts can provide JSON or other supported payload text. Schema validation and structured editor generation are separate capabilities and are not implied by this mapping.

The GUI adapter passes the body and selected content type to the existing REST operation execution and request factory path. Authentication, authorization, secret handling, and transport policy remain host-owned.
