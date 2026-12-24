#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SS14.Auth.Shared.Data;

namespace SS14.Auth.Shared.EngineVersions;

/// <summary>
/// The parts of an engine manifest entry that we care about.
/// </summary>
public sealed record EngineManifestEntry(bool Insecure = false, string? Redirect = null);

public static class EngineManifest
{
    /// <summary>
    /// Update <paramref name="versions"/> to match the manifest.
    /// </summary>
    /// <returns>True if anything changed.</returns>
    /// <exception cref="InvalidDataException">Thrown if the manifest is clearly broken.</exception>
    public static bool Apply(
        Dictionary<string, EngineVersion> versions,
        IReadOnlyDictionary<string, EngineManifestEntry> manifest,
        DateTime now)
    {
        // Never treat a broken upload as "everything is gone".
        if (manifest.Count == 0 || manifest.Values.Any(v => v == null))
            throw new InvalidDataException("Engine manifest is empty or contains null entries");

        var firstImport = versions.Count == 0;
        var changed = false;

        foreach (var (name, entry) in manifest)
        {
            if (!versions.TryGetValue(name, out var version))
            {
                version = new EngineVersion { Version = name };
                versions.Add(name, version);
                changed = true;
            }

            if (version.Revoked != entry.Insecure)
            {
                version.Revoked = entry.Insecure;
                version.RevokedAt = entry.Insecure && !firstImport ? now : null;
                changed = true;
            }

            var replacement = entry.Insecure ? FindReplacement(name, manifest) : null;
            if (version.Replacement != replacement)
            {
                version.Replacement = replacement;
                changed = true;
            }
        }

        foreach (var name in versions.Values.Where(v => !v.Revoked && !manifest.ContainsKey(v.Version))
                     .Select(v => v.Version).ToArray())
        {
            versions.Remove(name);
            changed = true;
        }

        foreach (var version in versions.Values.Where(v => v.Replacement != null && !manifest.ContainsKey(v.Version)))
        {
            // If there is nothing secure right now, remember the old one: it may get a redirect once a fixed build is out.
            var replacement = FindReplacement(version.Replacement!, manifest);
            if (replacement != null && version.Replacement != replacement)
            {
                version.Replacement = replacement;
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>
    /// Follow redirects to a secure version. Old redirects can point to versions that have since been revoked too.
    /// </summary>
    private static string? FindReplacement(string name, IReadOnlyDictionary<string, EngineManifestEntry> manifest)
    {
        var seen = new HashSet<string>();
        while (seen.Add(name) && manifest.TryGetValue(name, out var entry))
        {
            if (!entry.Insecure)
                return name;

            if (entry.Redirect == null)
                return null;

            name = entry.Redirect;
        }

        return null;
    }
}
