namespace ZyunSoft.Identity.ApiClient;

/// <summary>
/// Configuration values for connecting to the identity service.
/// </summary>
public sealed class IdentityApiClientOptions
{
    /// <summary>
    /// Base URL of the identity service API.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;
}
