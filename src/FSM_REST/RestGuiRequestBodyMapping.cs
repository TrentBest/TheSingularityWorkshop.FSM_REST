namespace TheSingularityWorkshop.FSM_REST;

/// <summary>Maps an operation request body to one host-provided GUI input.</summary>
/// <param name="InputName">Key used to resolve the body from the GUI input dictionary.</param>
/// <param name="ValueType">Renderer-neutral value hint, such as json or text.</param>
/// <param name="ContentType">Media type selected for the body.</param>
/// <param name="Required">Whether the operation requires a body.</param>
/// <param name="SourcePath">Optional host-owned application-state path supplying the body instead of user input.</param>
public sealed record RestGuiRequestBodyMapping(
    string InputName,
    string? ValueType,
    string? ContentType,
    bool Required,
    string? SourcePath = null)
{
    /// <summary>Validates the body input identity and optional media type.</summary>
    public RestGuiRequestBodyMapping Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(InputName);
        if (ContentType is not null && string.IsNullOrWhiteSpace(ContentType))
            throw new ArgumentException("A content type must be non-empty when supplied.", nameof(ContentType));
        if (SourcePath is not null && string.IsNullOrWhiteSpace(SourcePath))
            throw new ArgumentException("A body source path must be non-empty when supplied.", nameof(SourcePath));
        return this;
    }
}
