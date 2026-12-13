using TheSingularityWorkshop.FSM_REST.OpenApi;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class OpenApiResponseKeyTests
{
    [Fact]
    public void ImportsExactStatusRangeAndDefaultResponseKeys()
    {
        const string json = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Response keys", "version": "1" },
          "paths": {
            "/items": {
              "get": {
                "responses": {
                  "200": { "description": "OK" },
                  "2XX": { "description": "Any success" },
                  "default": { "description": "Other response" }
                }
              }
            }
          }
        }
        """;

        var result = OpenApiJsonImporter.Import(json);
        var operation = Assert.Single(result.Api.Operations);

        Assert.Equal(new[] { "200", "2XX", "default" },
            operation.ResponseDescriptors.Select(response => response.StatusCode));
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void WarnsAndSkipsMalformedOrOutOfRangeResponseKeys()
    {
        const string json = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Invalid response keys", "version": "1" },
          "paths": {
            "/items": {
              "get": {
                "responses": {
                  "099": { "description": "Below range" },
                  "600": { "description": "Above range" },
                  "0XX": { "description": "Invalid range" },
                  "2XY": { "description": "Invalid range token" },
                  "2000": { "description": "Too many digits" },
                  "DEFAULT": { "description": "Wrong default casing" },
                  "200": { "description": "Valid" }
                }
              }
            }
          }
        }
        """;

        var result = OpenApiJsonImporter.Import(json);
        var operation = Assert.Single(result.Api.Operations);

        Assert.Equal("200", Assert.Single(operation.ResponseDescriptors).StatusCode);
        Assert.Equal(6, result.Warnings.Count);
        Assert.All(result.Warnings, warning =>
            Assert.Contains("not a supported OpenAPI response key", warning, StringComparison.Ordinal));
    }

    [Fact]
    public void WarnsAndSkipsDuplicateResponseKeysWithoutFailingWholeImport()
    {
        const string json = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Duplicate response keys", "version": "1" },
          "paths": {
            "/items": {
              "get": {
                "responses": {
                  "200": { "description": "First" },
                  "200": { "description": "Duplicate" },
                  "201": { "description": "Created" }
                }
              }
            }
          }
        }
        """;

        var result = OpenApiJsonImporter.Import(json);
        var operation = Assert.Single(result.Api.Operations);

        Assert.Equal(new[] { "200", "201" },
            operation.ResponseDescriptors.Select(response => response.StatusCode));
        Assert.Contains(result.Warnings, warning =>
            warning.Contains("duplicates another response key", StringComparison.Ordinal));
    }
}
