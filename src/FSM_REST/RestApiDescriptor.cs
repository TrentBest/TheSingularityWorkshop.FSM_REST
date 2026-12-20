namespace TheSingularityWorkshop.FSM_REST;

/// <summary>Describes a REST API as a protocol-neutral collection of operations.</summary>
/// <remarks>
/// This type describes capability; it does not discover, execute, authenticate,
/// render, or host the API. Description-format adapters translate their own models
/// into this neutral representation. Collections are snapshotted at assignment so
/// later changes to caller-owned collections cannot mutate the descriptor.
/// </remarks>
/// <param name="Title">Human-readable API title.</param>
/// <param name="Version">Version supplied by the capability owner.</param>
/// <param name="Operations">Operations exposed by the API.</param>
/// <param name="Description">Optional API description.</param>
public sealed record RestApiDescriptor(
    string Title,
    string Version,
    IReadOnlyList<RestOperationDescriptor> Operations,
    string? Description = null)
{
    private string _title = RequireText(Title, nameof(Title));
    private string _version = RequireText(Version, nameof(Version));
    private IReadOnlyList<RestOperationDescriptor> _operations =
        SnapshotAndValidate(Operations, nameof(Operations));

    /// <summary>Gets the non-empty, human-readable API title.</summary>
    public string Title
    {
        get => _title;
        init => _title = RequireText(value, nameof(Title));
    }

    /// <summary>Gets the non-empty API version supplied by the capability owner.</summary>
    public string Version
    {
        get => _version;
        init => _version = RequireText(value, nameof(Version));
    }

    /// <summary>Gets a read-only snapshot of the operations exposed by the API.</summary>
    public IReadOnlyList<RestOperationDescriptor> Operations
    {
        get => _operations;
        init => _operations = SnapshotAndValidate(value, nameof(Operations));
    }

    /// <summary>Gets the number of operations described by the API.</summary>
    public int OperationCount => Operations.Count;

    private static IReadOnlyList<RestOperationDescriptor> SnapshotAndValidate(
        IReadOnlyList<RestOperationDescriptor> values, string paramName)
    {
        var snapshot = Snapshot(values, paramName);
        var operationIds = new HashSet<string>(StringComparer.Ordinal);
        var methodPaths = new HashSet<(string Method, string Path)>();
        var routeTemplates = new HashSet<(string Method, string Template)>();

        foreach (var operation in snapshot)
        {
            if (!operationIds.Add(operation.OperationId))
            {
                throw new ArgumentException(
                    $"Operation IDs must be unique within an API. Duplicate: '{operation.OperationId}'.",
                    paramName);
            }

            // HTTP methods and URI paths are case-sensitive identifiers. Keep the
            // descriptor's exact values; do not silently normalize caller metadata.
            if (!methodPaths.Add((operation.Method, operation.Path)))
            {
                throw new ArgumentException(
                    $"An API cannot describe the same method and path more than once: '{operation.Method} {operation.Path}'.",
                    paramName);
            }

            // Validate the template while canonicalizing parameter names. A malformed
            // brace sequence must not evade collision detection and fail only at invocation.
            var template = NormalizeRouteTemplate(operation.Path, paramName);
            if (!routeTemplates.Add((operation.Method, template)))
            {
                throw new ArgumentException(
                    $"An API cannot describe an equivalent route template more than once: '{operation.Method} {template}'.",
                    paramName);
            }
        }

        return snapshot;
    }

    private static string NormalizeRouteTemplate(string path, string paramName)
    {
        var template = new System.Text.StringBuilder(path.Length);
        var insideParameter = false;
        var parameterLength = 0;

        foreach (var character in path)
        {
            if (character == '{')
            {
                if (insideParameter)
                    throw InvalidRouteTemplate(path, paramName);

                insideParameter = true;
                parameterLength = 0;
                continue;
            }

            if (character == '}')
            {
                if (!insideParameter || parameterLength == 0)
                    throw InvalidRouteTemplate(path, paramName);

                insideParameter = false;
                template.Append("{}");
                continue;
            }

            if (insideParameter)
                parameterLength++;
            else
                template.Append(character);
        }

        if (insideParameter)
            throw InvalidRouteTemplate(path, paramName);

        return template.ToString();
    }

    private static ArgumentException InvalidRouteTemplate(string path, string paramName) =>
        new($"Operation path contains a malformed route parameter template: '{path}'.", paramName);

    private static string RequireText(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Value cannot be null or whitespace.", paramName);
        return value;
    }

    private static IReadOnlyList<T> Snapshot<T>(IReadOnlyList<T> values, string paramName)
    {
        ArgumentNullException.ThrowIfNull(values, paramName);
        var copy = values.ToArray();
        if (copy.Any(value => value is null))
            throw new ArgumentException("Collections cannot contain null entries.", paramName);
        return Array.AsReadOnly(copy);
    }
}
