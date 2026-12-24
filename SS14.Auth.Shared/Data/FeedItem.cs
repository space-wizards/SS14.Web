#nullable enable

using System;

namespace SS14.Auth.Shared.Data;

/// <summary>
/// An item in one of our public RSS feeds.
/// </summary>
public sealed class FeedItem
{
    public Guid Id { get; set; }

    /// <summary>
    /// The feed this item is in, see <see cref="FeedNames"/>.
    /// </summary>
    public string Feed { get; set; } = default!;

    public DateTime Time { get; set; }

    public string Title { get; set; } = default!;

    /// <summary>
    /// Contents as HTML.
    /// </summary>
    public string Description { get; set; } = default!;
}

/// <summary>
/// Values for <see cref="FeedItem.Feed"/>. These are stored in the database.
/// </summary>
public static class FeedNames
{
    /// <summary>
    /// Engine revocations.
    /// </summary>
    public const string Engine = "engine";
}
