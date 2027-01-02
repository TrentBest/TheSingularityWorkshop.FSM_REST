namespace TheSingularityWorkshop.FSM_REST;

/// <summary>Extends a REST transport with response-body reads bounded by a caller-supplied byte limit.</summary>
/// <remarks>
/// Implementations must stop reading after at most <paramref name="maximumResponseBytes"/> plus
/// one detection byte. The returned response indicates whether the body was truncated.
/// </remarks>
public interface IRestBoundedResponseTransport : IRestTransport
{
    /// <summary>Sends a request while limiting response-body materialization.</summary>
    /// <param name="request">Request to send.</param>
    /// <param name="maximumResponseBytes">Maximum response-body bytes retained.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The observed response, with truncation metadata when the limit is exceeded.</returns>
    Task<RestResponse> SendAsync(
        RestRequest request,
        long maximumResponseBytes,
        CancellationToken cancellationToken = default);
}
