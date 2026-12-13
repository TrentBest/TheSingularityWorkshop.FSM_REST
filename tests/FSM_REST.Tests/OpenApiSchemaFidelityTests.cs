using TheSingularityWorkshop.FSM_REST.OpenApi;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class OpenApiSchemaFidelityTests
{
    [Fact]
    public void WarnsForNestedReferencesAndCompositionThatScalarDescriptorsCannotPreserve()
    {
        const string json = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Schema fidelity", "version": "1" },
          "paths": {
            "/items": {
              "get": {
                "responses": {
                  "200": {
                    "description": "OK",
                    "content": {
                      "application/json": {
                        "schema": {
                          "type": "object",
                          "properties": {
                            "item": { "$ref": "#/components/schemas/Item" },
                            "state": { "type": "string", "enum": ["ready", "done"] }
                          },
                          "required": ["item"],
                          "allOf": [{ "type": "object", "properties": { "id": { "type": "integer" } } }]
                        }
                      }
                    }
                  }
                }
              }
            }
          },
          "components": {
            "schemas": {
              "Item": { "type": "object", "properties": { "name": { "type": "string" } } }
            }
          }
        }
        """;

        var result = OpenApiJsonImporter.Import(json);

        Assert.Contains(result.Warnings, warning => warning.Contains("Schema keyword '$ref'", StringComparison.Ordinal));
        Assert.Contains(result.Warnings, warning => warning.Contains("Schema keyword 'enum'", StringComparison.Ordinal));
        Assert.Contains(result.Warnings, warning => warning.Contains("Schema keyword 'required'", StringComparison.Ordinal));
        Assert.Contains(result.Warnings, warning => warning.Contains("Schema keyword 'allOf'", StringComparison.Ordinal));
        Assert.Contains(result.Warnings, warning => warning.Contains("Schema keyword 'properties'", StringComparison.Ordinal));
    }

    [Fact]
    public void DoesNotWarnForSimpleScalarSchemaHints()
    {
        const string json = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Scalar schema", "version": "1" },
          "paths": {
            "/items": {
              "get": {
                "responses": {
                  "200": {
                    "description": "OK",
                    "content": {
                      "application/json": {
                        "schema": { "type": "string", "format": "uuid" }
                      }
                    }
                  }
                }
              }
            }
          }
        }
        """;

        var result = OpenApiJsonImporter.Import(json);

        Assert.Empty(result.Warnings);
        var response = Assert.Single(Assert.Single(result.Api.Operations).ResponseDescriptors);
        Assert.Equal("string", response.SchemaType);
        Assert.Equal("uuid", response.SchemaFormat);
    }
}
