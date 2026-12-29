namespace TheSingularityWorkshop.FSM_REST.GUI;

/// <summary>Builds a GUI-ready operation mapping directly from a REST operation descriptor.</summary>
/// <remarks>
/// This is the descriptor-to-input step for API pickers: hosts do not need to hand-author one
/// input mapping per OpenAPI parameter. Values remain unbound until the host supplies source paths
/// or user input at execution time. Authentication secrets and transport policy remain host-owned.
/// </remarks>
public static class RestGuiOperationMappingFactory
{
    /// <summary>Creates an operation mapping with one generated input for each declared parameter.</summary>
    /// <param name="operation">The selected REST operation.</param>
    /// <param name="resultTarget">Optional host state/view target for the response.</param>
    /// <param name="inputLabel">Optional label override; defaults to parameter descriptions or names.</param>
    public static RestGuiMapping Create(
        RestOperationDescriptor operation,
        string? resultTarget = null,
        Func<RestParameterDescriptor, string>? inputLabel = null)
    {
        ArgumentNullException.ThrowIfNull(operation);

        var inputs = operation.Parameters
            .Select(parameter => new RestGuiInputMapping(
                parameter.Name,
                ResolveLabel(parameter, inputLabel),
                ResolveControl(parameter),
                SourcePath: null,
                Required: parameter.Required))
            .ToArray();

        var actionLabel = string.IsNullOrWhiteSpace(operation.Summary)
            ? operation.PaletteLabel
            : operation.Summary!;

        var requestBody = operation.RequestBody is null
            ? null
            : new RestGuiRequestBodyMapping(
                "$body",
                ResolveBodyValueType(operation.RequestBody),
                operation.RequestBody.MediaTypes.FirstOrDefault(),
                operation.RequestBody.Required);

        return new RestGuiMapping(
            operation,
            actionLabel,
            "rest-operation",
            inputs,
            resultTarget: resultTarget,
            requestBody: requestBody);
    }

    private static string ResolveLabel(
        RestParameterDescriptor parameter,
        Func<RestParameterDescriptor, string>? inputLabel)
    {
        var label = inputLabel?.Invoke(parameter);
        if (!string.IsNullOrWhiteSpace(label))
            return label;

        return string.IsNullOrWhiteSpace(parameter.Description)
            ? parameter.Name
            : parameter.Description!;
    }

    private static string ResolveBodyValueType(RestRequestBodyDescriptor body)
    {
        var type = body.SchemaType?.Trim().ToLowerInvariant();
        return type switch
        {
            "object" or "array" => "json",
            "integer" or "number" => "number",
            "boolean" => "checkbox",
            _ => "text"
        };
    }

    private static string ResolveControl(RestParameterDescriptor parameter)
    {
        var type = parameter.Type?.Trim().ToLowerInvariant();
        var format = parameter.Format?.Trim().ToLowerInvariant();

        if (type is "boolean" or "bool")
            return "checkbox";
        if (type is "integer" or "number" or "int" or "long" or "float" or "double" or "decimal")
            return "number";
        if (format is "date" or "date-time")
            return "date-time";
        if (format is "password")
            return "password";

        return "text";
    }
}
