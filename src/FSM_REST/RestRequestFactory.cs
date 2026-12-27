namespace TheSingularityWorkshop.FSM_REST;

/// <summary>
/// Binds runtime parameter values to a REST operation and produces an executable request.
/// </summary>
/// <remarks>
/// This factory deliberately stops at request construction. It does not send requests,
/// authenticate callers, cache responses, or interpret response payloads.
/// </remarks>
public static class RestRequestFactory
{
    /// <summary>
    /// Creates a request from a REST operation and its runtime values.
    /// </summary>
    /// <param name="operation">Operation whose path and parameter metadata define the request.</param>
    /// <param name="baseUri">Absolute base URI of the remote API.</param>
    /// <param name="parameters">Runtime values keyed by the parameter names declared by the operation.</param>
    /// <param name="headers">Additional request headers.</param>
    /// <param name="body">Optional request body.</param>
    /// <param name="contentType">Optional request content type.</param>
    /// <returns>An executable <see cref="RestRequest"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="operation"/> or <paramref name="baseUri"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the base URI is invalid for an API root, a required parameter is missing, or an unsupported parameter location is declared.</exception>
    public static RestRequest Create(
        RestOperationDescriptor operation,
        Uri baseUri,
        IReadOnlyDictionary<string, string?>? parameters = null,
        IReadOnlyDictionary<string, string>? headers = null,
        string? body = null,
        string? contentType = null)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return Create(
            new RestOperationBinding(operation, parameters),
            baseUri,
            headers,
            body,
            contentType);
    }

    /// <summary>
    /// Creates a request from a runtime operation binding.
    /// </summary>
    /// <param name="binding">Reusable operation plus runtime parameter values.</param>
    /// <param name="baseUri">Absolute base URI of the remote API.</param>
    /// <param name="headers">Additional request headers.</param>
    /// <param name="body">Optional request body.</param>
    /// <param name="contentType">Optional request content type.</param>
    /// <returns>An executable request for one operation invocation.</returns>
    public static RestRequest Create(
        RestOperationBinding binding,
        Uri baseUri,
        IReadOnlyDictionary<string, string>? headers = null,
        string? body = null,
        string? contentType = null)
    {
        ArgumentNullException.ThrowIfNull(binding);
        var operation = binding.Operation;

        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(baseUri);

        if (!baseUri.IsAbsoluteUri)
            throw new ArgumentException("The REST base URI must be absolute.", nameof(baseUri));

        if (!string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment))
            throw new ArgumentException(
                "The REST base URI must not contain a query or fragment.",
                nameof(baseUri));

        const string methodTokenPunctuation = "!#$%&'*+-.^_\u0060|~";
        if (string.IsNullOrWhiteSpace(operation.Method) ||
            operation.Method.Any(character =>
                !char.IsAsciiLetterOrDigit(character) && !methodTokenPunctuation.Contains(character)))
            throw new ArgumentException("The REST operation must declare a valid HTTP method token.", nameof(operation));

        if (string.IsNullOrWhiteSpace(operation.Path))
            throw new ArgumentException("The REST operation path must not be empty.", nameof(operation));

        if (operation.Path.Contains('?') || operation.Path.Contains('#') ||
            operation.Path.Contains('\\\\') ||
            operation.Path.StartsWith("//", StringComparison.Ordinal) ||
            System.Text.RegularExpressions.Regex.IsMatch(
                operation.Path, @"^[A-Za-z][A-Za-z0-9+.-]*:") ||
            ContainsMalformedPercentEscape(operation.Path))
            throw new ArgumentException(
                "The REST operation path must be a relative path without a query or fragment.",
                nameof(operation));

        // Relative URI resolution normalizes dot segments and could otherwise escape the API base path.
        // Check decoded segments too, so encoded dot-segment variants cannot bypass the boundary.
        foreach (var segment in operation.Path.Split('/'))
        {
            var decodedSegment = Uri.UnescapeDataString(segment);
            if (decodedSegment is "." or "..")
                throw new ArgumentException(
                    "The REST operation path must not contain dot segments.",
                    nameof(operation));
        }

        ArgumentNullException.ThrowIfNull(operation.Parameters);
        ValidateParameterDescriptors(operation.Parameters);

        var pathPlaceholders = System.Text.RegularExpressions.Regex.Matches(
                operation.Path, @"\{([^{}]+)\}")
            .Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
        var declaredPathParameterNames = operation.Parameters
            .Where(parameter => string.Equals(parameter.Location, "path", StringComparison.OrdinalIgnoreCase))
            .Select(parameter => parameter.Name)
            .ToHashSet(StringComparer.Ordinal);
        var missingPathDeclarations = pathPlaceholders
            .Where(name => !declaredPathParameterNames.Contains(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        if (missingPathDeclarations.Length > 0)
            throw new ArgumentException(
                $"The operation path contains undeclared path parameter(s): {string.Join(", ", missingPathDeclarations)}.",
                nameof(operation));

        var unusedPathDeclarations = declaredPathParameterNames
            .Where(name => !pathPlaceholders.Contains(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        if (unusedPathDeclarations.Length > 0)
            throw new ArgumentException(
                $"Path parameter declaration(s) do not appear in the operation path: {string.Join(", ", unusedPathDeclarations)}.",
                nameof(operation));

        var values = binding.Parameters;
        var declaredParameterNames = operation.Parameters
            .Select(parameter => parameter.Name)
            .ToHashSet(StringComparer.Ordinal);
        var unknownParameterNames = values.Keys
            .Where(name => !declaredParameterNames.Contains(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        if (unknownParameterNames.Length > 0)
            throw new ArgumentException(
                $"Runtime values were supplied for undeclared REST parameter(s): {string.Join(", ", unknownParameterNames)}.",
                nameof(binding));
        var requestHeaders = headers is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase);

        ValidateRequestBody(operation.RequestBody, body, contentType);


        foreach (var header in requestHeaders)
        {
            if (!IsHttpToken(header.Key))
                throw new ArgumentException($"Invalid HTTP header name '{header.Key}'.", nameof(headers));

            if (header.Value is null)
                throw new ArgumentException(
                    $"HTTP header '{header.Key}' must have a non-null value.",
                    nameof(headers));

            if (header.Value.Any(character =>
                    character is '\r' or '\n' ||
                    (char.IsControl(character) && character != '\t')))
                throw new ArgumentException(
                    $"HTTP header '{header.Key}' contains an invalid control character.",
                    nameof(headers));
        }

        var path = operation.Path;
        var query = new List<string>();
        var cookies = new List<string>();

        foreach (var parameter in operation.Parameters)
        {
            var supplied = values.TryGetValue(parameter.Name, out var value) && value is not null;
            if (!supplied)
            {
                if (parameter.Required)
                    throw new ArgumentException(
                        $"Required REST parameter '{parameter.Name}' was not supplied.",
                        nameof(binding));

                continue;
            }

            // An explicit empty string is a value, not the same thing as an absent/null value.
            // Empty path segments are rejected because they cannot safely identify a path value.
            switch (parameter.Location.ToLowerInvariant())
            {
                case "path":
                    if (value!.Length == 0)
                        throw new ArgumentException(
                            $"Path parameter '{parameter.Name}' must not be empty.",
                            nameof(binding));
                    // Escaping a dot segment does not make it safe: Uri canonicalization
                    // still treats "." and ".." as path navigation when resolving the URI.
                    if (value is "." or "..")
                        throw new ArgumentException(
                            $"Path parameter '{parameter.Name}' must not be a dot segment.",
                            nameof(binding));
                    path = path.Replace(
                        "{" + parameter.Name + "}",
                        Uri.EscapeDataString(value),
                        StringComparison.Ordinal);
                    break;

                case "query":
                    query.Add($"{Uri.EscapeDataString(parameter.Name)}={Uri.EscapeDataString(value!)}");
                    break;

                case "header":
                    if (value!.Any(character =>
                            character is '\r' or '\n' ||
                            (char.IsControl(character) && character != '\t')))
                        throw new ArgumentException(
                            $"HTTP header parameter '{parameter.Name}' contains an invalid control character.",
                            nameof(binding));
                    requestHeaders[parameter.Name] = value!;
                    break;

                case "cookie":
                    cookies.Add($"{parameter.Name}={Uri.EscapeDataString(value!)}");
                    break;
            }
        }

        foreach (var placeholder in operation.Parameters.Where(x =>
                     string.Equals(x.Location, "path", StringComparison.OrdinalIgnoreCase)))
        {
            if (path.Contains("{" + placeholder.Name + "}", StringComparison.Ordinal))
                throw new ArgumentException(
                    $"Path parameter '{placeholder.Name}' was not bound.",
                    nameof(binding));
        }

        // Never send a template token literally when the descriptor forgot to declare it.
        if (path.Contains('{') || path.Contains('}'))
            throw new ArgumentException(
                "The operation path contains an unresolved template placeholder.",
                nameof(operation));

        if (cookies.Count > 0)
        {
            var parameterCookies = string.Join("; ", cookies);
            requestHeaders["Cookie"] = requestHeaders.TryGetValue("Cookie", out var existingCookies)
                && !string.IsNullOrWhiteSpace(existingCookies)
                    ? $"{existingCookies.TrimEnd(';', ' ')}; {parameterCookies}"
                    : parameterCookies;
        }

        var relativePath = path.TrimStart('/');
        if (!baseUri.AbsolutePath.EndsWith("/", StringComparison.Ordinal))
            baseUri = new Uri(baseUri.AbsoluteUri + "/", UriKind.Absolute);

        var uri = new Uri(baseUri, relativePath);
        if (query.Count > 0)
        {
            var separator = string.IsNullOrEmpty(uri.Query) ? "?" : "&";
            uri = new Uri(uri + separator + string.Join("&", query), UriKind.Absolute);
        }

        return new RestRequest(
            operation.Method,
            uri,
            requestHeaders,
            body,
            contentType);
    }


    private static void ValidateRequestBody(
        RestRequestBodyDescriptor? descriptor,
        string? body,
        string? contentType)
    {
        if (body is null)
        {
            if (descriptor?.Required == true)
                throw new ArgumentException(
                    "The REST operation requires a request body.",
                    nameof(body));

            if (contentType is not null)
                throw new ArgumentException(
                    "A content type cannot be supplied without a request body.",
                    nameof(contentType));

            return;
        }

        if (body is null)
            return;

        var effectiveContentType = contentType ?? "application/json";
        if (!System.Net.Http.Headers.MediaTypeHeaderValue.TryParse(
                effectiveContentType, out var actualMediaType) ||
            actualMediaType is null)
            throw new ArgumentException(
                "The request content type must be a valid media type.",
                nameof(contentType));

        if (descriptor is null || descriptor.MediaTypes.Count == 0)
            return;

        var actualType = actualMediaType.MediaType;
        if (string.IsNullOrWhiteSpace(actualType))
            throw new ArgumentException(
                "The request content type must include a media type.",
                nameof(contentType));

        var accepted = descriptor.MediaTypes.Any(value =>
            IsAcceptedMediaType(value, actualType));

        if (!accepted)
            throw new ArgumentException(
                $"Request content type '{effectiveContentType}' is not accepted by the REST operation.",
                nameof(contentType));
    }

    private static bool IsAcceptedMediaType(string accepted, string actual)
    {
        if (!System.Net.Http.Headers.MediaTypeHeaderValue.TryParse(
                accepted, out var acceptedMediaType) ||
            acceptedMediaType is null)
            return false;

        var acceptedType = acceptedMediaType.MediaType;
        if (string.IsNullOrWhiteSpace(acceptedType))
            return false;

        if (acceptedType == "*/*" ||
            string.Equals(acceptedType, actual, StringComparison.OrdinalIgnoreCase))
            return true;

        var separator = acceptedType.IndexOf('/');
        return separator > 0 &&
               acceptedType[(separator + 1)..] == "*" &&
               actual.StartsWith(
                   acceptedType[..(separator + 1)],
                   StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidateParameterDescriptors(IReadOnlyList<RestParameterDescriptor> parameters)
    {
        var seen = new HashSet<(string Location, string Name)>(new ParameterIdentityComparer());
        var seenBindingNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var parameter in parameters)
        {
            if (parameter is null)
                throw new ArgumentException("REST parameter descriptors must not contain null entries.", nameof(parameters));

            if (string.IsNullOrWhiteSpace(parameter.Name))
                throw new ArgumentException("REST parameter names must not be empty.", nameof(parameters));

            var location = parameter.Location?.ToLowerInvariant();
            if (location is not ("path" or "query" or "header" or "cookie"))
                throw new ArgumentException(
                    $"Unsupported REST parameter location '{parameter.Location}'.",
                    nameof(parameters));

            if (location is "header" or "cookie" && !IsHttpToken(parameter.Name))
                throw new ArgumentException(
                    $"Invalid {location} parameter name '{parameter.Name}'.",
                    nameof(parameters));

            if (!seenBindingNames.Add(parameter.Name) || !seen.Add((location, parameter.Name)))
                throw new ArgumentException(
                    $"Duplicate REST parameter descriptor '{parameter.Name}'. " +
                    "The core binding dictionary requires unique parameter names and does not support repeated values.",
                    nameof(parameters));
        }
    }

    private sealed class ParameterIdentityComparer : IEqualityComparer<(string Location, string Name)>
    {
        public bool Equals((string Location, string Name) x, (string Location, string Name) y)
        {
            var nameComparer = string.Equals(x.Location, "header", StringComparison.Ordinal)
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;
            return StringComparer.Ordinal.Equals(x.Location, y.Location) &&
                   nameComparer.Equals(x.Name, y.Name);
        }

        public int GetHashCode((string Location, string Name) value)
        {
            var nameComparer = string.Equals(value.Location, "header", StringComparison.Ordinal)
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;
            return HashCode.Combine(StringComparer.Ordinal.GetHashCode(value.Location), nameComparer.GetHashCode(value.Name));
        }
    }

    private static bool ContainsMalformedPercentEscape(string value)
    {
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] != '%')
                continue;

            if (index + 2 >= value.Length ||
                !Uri.IsHexDigit(value[index + 1]) ||
                !Uri.IsHexDigit(value[index + 2]))
                return true;

            index += 2;
        }

        return false;
    }

    private static bool IsHttpToken(string value)
    {
        if (string.IsNullOrEmpty(value))
            return false;

        const string punctuation = "!#$%&'*+-.^_`|~";
        return value.All(character =>
            char.IsAsciiLetterOrDigit(character) || punctuation.Contains(character));
    }
}
