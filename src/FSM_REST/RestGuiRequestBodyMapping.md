# RestGuiRequestBodyMapping

**Purpose:** Describe the single raw request-body input exposed by a GUI mapping.

The mapping identifies the key used in the host's user-input dictionary, a renderer-neutral value hint, the selected media type, and whether the body is required. The body remains a string at this boundary; hosts can provide JSON or other supported payload text. Schema validation and structured editor generation are separate capabilities and are not implied by this mapping.

The GUI adapter passes the body and selected content type to the existing REST operation execution and request factory path. Authentication, authorization, secret handling, and transport policy remain host-owned.
