using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SS14.Auth.Shared.Data;

namespace SS14.Auth.Feeds;

/// <param name="Link">The page the feed is about.</param>
/// <param name="FeedUrl">Public address of the feed itself.</param>
public sealed record RssFeedInfo(string Title, string Description, string Link, string FeedUrl);

/// <summary>
/// Generates RSS feeds.
/// </summary>
public static class RssFeed
{
    public const int MaxItems = 50;

    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";

    /// <param name="items">Items to put in the feed, newest first.</param>
    public static byte[] Create(RssFeedInfo info, IEnumerable<FeedItem> items, DateTime updated)
    {
        var document = new XDocument(
            new XElement("rss",
                new XAttribute("version", "2.0"),
                new XAttribute(XNamespace.Xmlns + "atom", Atom),
                new XElement("channel",
                    new XElement("title", info.Title),
                    new XElement("link", info.Link),
                    new XElement("description", info.Description),
                    new XElement("language", "en"),
                    new XElement("lastBuildDate", FormatDate(updated)),
                    new XElement(Atom + "link",
                        new XAttribute("href", info.FeedUrl),
                        new XAttribute("rel", "self"),
                        new XAttribute("type", "application/rss+xml")),
                    items.Select(i => new XElement("item",
                        new XElement("title", i.Title),
                        new XElement("link", info.Link),
                        new XElement("guid", new XAttribute("isPermaLink", "false"), i.Id),
                        new XElement("pubDate", FormatDate(i.Time)),
                        new XElement("description", i.Description))))));

        using var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true }))
        {
            document.Save(writer);
        }

        return stream.ToArray();
    }

    private static string FormatDate(DateTime date) => date.ToString("R", CultureInfo.InvariantCulture);
}
