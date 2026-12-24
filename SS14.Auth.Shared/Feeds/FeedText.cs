#nullable enable

using System.Net;
using System.Text;

namespace SS14.Auth.Shared.Feeds;

public static class FeedText
{
    /// <summary>
    /// Encode plain text so that it can be used in the HTML of a feed item.
    /// </summary>
    public static string Encode(string text)
    {
        // Control characters can't be represented in XML at all, not even escaped.
        var valid = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value is '\t' or '\n' or '\r' or >= 0x20 and not (0xFFFE or 0xFFFF))
                valid.Append(rune.ToString());
        }

        return WebUtility.HtmlEncode(valid.ToString());
    }
}
