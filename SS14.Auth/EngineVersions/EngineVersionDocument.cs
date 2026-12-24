using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using SS14.Auth.Feeds;
using SS14.Auth.Shared.Data;

namespace SS14.Auth.EngineVersions;

/// <summary>
/// A signed document about engine versions, exactly as it is sent to clients.
/// </summary>
public sealed record EngineVersionDocument(byte[] Body, string Signature, string ETag, DateTime Updated)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <remarks>
    /// The body must be identical for identical data, so that all auth instances give the same ETag.
    /// </remarks>
    public static EngineVersionDocument CreateList(
        IReadOnlyCollection<EngineVersion> versions,
        EngineVersionState state,
        ECDsa key)
    {
        var secure = versions.Where(v => !v.Revoked).Select(v => v.Version).ToHashSet();

        var data = new Model(
            state.Updated,
            state.Checked,
            secure.Order(StringComparer.Ordinal).ToArray(),
            new SortedDictionary<string, RevokedModel>(
                versions.Where(v => v.Revoked).ToDictionary(
                    v => v.Version,
                    v => new RevokedModel(
                        v.RevokedAt,
                        v.Replacement != null && secure.Contains(v.Replacement) ? v.Replacement : null,
                        v.Comment)),
                StringComparer.Ordinal));

        return Sign(JsonSerializer.SerializeToUtf8Bytes(data, JsonOptions), state, key);
    }

    /// <seealso cref="FeedNames.Engine"/>
    public static EngineVersionDocument CreateFeed(
        IReadOnlyCollection<FeedItem> items,
        EngineVersionState state,
        EngineVersionOptions options,
        ECDsa key)
    {
        var info = new RssFeedInfo(
            "RobustToolbox revoked versions",
            "RobustToolbox versions that are insecure and must no longer be used.",
            options.PublicUrl,
            options.PublicFeedUrl);

        return Sign(RssFeed.Create(info, items, state.Updated), state, key);
    }

    private static EngineVersionDocument Sign(byte[] body, EngineVersionState state, ECDsa key)
    {
        // DER is what most tools, such as OpenSSL, expect.
        var signature = key.SignData(body, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);

        return new EngineVersionDocument(
            body,
            Convert.ToBase64String(signature),
            $"\"{Convert.ToHexString(SHA256.HashData(body))}\"",
            state.Updated);
    }

    private sealed record Model(
        DateTime Updated,
        DateTime Checked,
        string[] Secure,
        SortedDictionary<string, RevokedModel> Revoked);

    private sealed record RevokedModel(DateTime? RevokedAt, string? Replacement, string Comment);
}
