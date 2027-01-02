namespace TheSingularityWorkshop.FSM_REST;

/// <summary>Host-owned authorization seam for inspecting a remote endpoint.</summary>
/// <remarks>Implementations should enforce destination allow-lists, DNS/IP policy, tenant permissions, and any redirect policy before network access. FSM_REST does not provide a permissive default.</remarks>
public interface IRestEndpointAccessPolicy
{
    /// <summary>Determines whether the host permits an inspection request to the supplied URI.</summary>
    Task<bool> IsAllowedAsync(Uri endpoint, CancellationToken cancellationToken = default);
}
