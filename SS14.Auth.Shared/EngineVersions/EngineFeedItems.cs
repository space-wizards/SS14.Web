#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using SS14.Auth.Shared.Data;
using SS14.Auth.Shared.Feeds;

namespace SS14.Auth.Shared.EngineVersions;

/// <summary>
/// Creates <see cref="FeedItem"/>s for the <see cref="FeedNames.Engine"/> feed.
/// </summary>
public static class EngineFeedItems
{
    /// <summary>
    /// Create a single item for all versions revoked by the same manifest update,
    /// so that a security release doesn't cause dozens of notifications.
    /// </summary>
    public static FeedItem ForRevocation(DateTime time, IReadOnlyCollection<EngineVersion> versions)
    {
        var title = versions.Count == 1
            ? $"RobustToolbox {versions.Single().Version} has been revoked"
            : $"{versions.Count} RobustToolbox versions have been revoked";

        var description = new StringBuilder("<ul>");
        foreach (var version in versions.OrderBy(v => v.Version, StringComparer.Ordinal))
        {
            description.Append("<li>").Append(FeedText.Encode(version.Version));

            if (version.Replacement != null)
                description.Append(": update to ").Append(FeedText.Encode(version.Replacement));

            description.Append("</li>");
        }

        description.Append("</ul>");
        return Create(time, title, description.ToString());
    }

    /// <summary>
    /// Create an item for a comment on versions that were revoked together.
    /// </summary>
    public static FeedItem ForBatchComment(
        DateTime time,
        DateTime revokedAt,
        IReadOnlyCollection<string> versions,
        string comment)
    {
        var date = revokedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var title = versions.Count == 1
            ? $"About RobustToolbox {versions.Single()}, revoked on {date}"
            : $"About the {versions.Count} RobustToolbox versions revoked on {date}";

        return Create(time, title, FeedText.Encode(comment));
    }

    private static FeedItem Create(DateTime time, string title, string description)
    {
        return new FeedItem
        {
            Id = Guid.NewGuid(),
            Feed = FeedNames.Engine,
            Time = time,
            Title = title,
            Description = description
        };
    }
}
