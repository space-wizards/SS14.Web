namespace SS14.Auth.EngineVersions;

public sealed class EngineVersionOptions
{
    public const string Position = "EngineVersions";

    /// <summary>
    /// Where the engine manifest is fetched fro
    /// </summary>
    public string ManifestUrl { get; set; } = "https://robust-builds.fallback.cdn.spacestation14.com/manifest.json";

    /// <summary>
    /// The address of our own engine version list, as sent to launchers.
    /// </summary>
    public string PublicUrl { get; set; } = "https://auth.spacestation14.com/api/engine/versions";

    /// <summary>
    /// The address of our own RSS feed of revocations.
    /// </summary>
    public string PublicFeedUrl { get; set; } = "https://auth.spacestation14.com/api/engine/revocations.rss";

    /// <summary>
    /// Path to a PEM file with the ECDSA P-256 private key used to sign the list.
    /// The list is not served if this isn't set.
    /// </summary>
    public string? SigningKeyPath { get; set; }

    /// <summary>
    /// Token the build server uses to tell us that the manifest changed. Refreshing on request is disabled if not set.
    /// </summary>
    public string? RefreshToken { get; set; }
}
