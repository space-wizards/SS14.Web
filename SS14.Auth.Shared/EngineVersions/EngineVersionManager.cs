#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Internal;
using SS14.Auth.Shared.Data;

namespace SS14.Auth.Shared.EngineVersions;

/// <summary>
/// Modifies the stored <see cref="EngineVersion"/>s.
/// </summary>
public sealed class EngineVersionManager(ApplicationDbContext dbContext, ISystemClock systemClock)
{
    // Arbitrary, just has to be unique in the database.
    private const long AdvisoryLockId = 0x5531345F454E47;

    /// <returns>True if anything changed.</returns>
    public async Task<bool> UpdateFromManifest(
        Func<CancellationToken, Task<IReadOnlyDictionary<string, EngineManifestEntry>>> fetchManifest,
        CancellationToken cancel = default)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(cancel);
        await Lock(cancel);

        var manifest = await fetchManifest(cancel);
        var existing = await dbContext.EngineVersions.ToDictionaryAsync(v => v.Version, cancel);
        var updated = new Dictionary<string, EngineVersion>(existing);

        var now = systemClock.UtcNow.UtcDateTime;
        var changed = EngineManifest.Apply(updated, manifest, now);

        dbContext.EngineVersions.AddRange(updated.Values.Where(v => !existing.ContainsKey(v.Version)));
        dbContext.EngineVersions.RemoveRange(existing.Values.Where(v => !updated.ContainsKey(v.Version)));

        var revoked = updated.Values.Where(v => v.Revoked && v.RevokedAt == now).ToArray();
        if (revoked.Length > 0)
            dbContext.FeedItems.Add(EngineFeedItems.ForRevocation(now, revoked));

        var state = await GetState(cancel);
        state.Checked = now;
        if (changed)
            state.Updated = now;

        await dbContext.SaveChangesAsync(cancel);
        await tx.CommitAsync(cancel);
        return changed;
    }

    /// <returns>The amount of versions that were changed.</returns>
    public Task<int> SetComment(
        IReadOnlyCollection<string> versions,
        string comment,
        CancellationToken cancel = default)
    {
        return SetComment(v => versions.Contains(v.Version), comment, null, cancel);
    }

    /// <summary>
    /// Set the comment of all versions that were revoked together, and post it to the RSS feed.
    /// </summary>
    /// <param name="overwrite">If false, versions that already have a comment are left alone.</param>
    /// <returns>The amount of versions that were changed.</returns>
    public Task<int> SetBatchComment(
        DateTime revokedAt,
        string comment,
        bool overwrite,
        CancellationToken cancel = default)
    {
        return SetComment(
            v => v.Revoked && v.RevokedAt == revokedAt && (overwrite || v.Comment == ""),
            comment,
            revokedAt,
            cancel);
    }

    private async Task<int> SetComment(
        Expression<Func<EngineVersion, bool>> filter,
        string comment,
        DateTime? postForBatch,
        CancellationToken cancel)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(cancel);
        await Lock(cancel);

        var toChange = await dbContext.EngineVersions
            .Where(filter)
            .Where(v => v.Comment != comment)
            .ToListAsync(cancel);

        if (toChange.Count == 0)
            return 0;

        foreach (var version in toChange)
        {
            version.Comment = comment;
        }

        var now = systemClock.UtcNow.UtcDateTime;

        if (postForBatch is { } revokedAt && comment != "")
        {
            var batch = await dbContext.EngineVersions
                .Where(v => v.Revoked && v.RevokedAt == revokedAt)
                .Select(v => v.Version)
                .ToArrayAsync(cancel);

            dbContext.FeedItems.Add(EngineFeedItems.ForBatchComment(now, revokedAt, batch, comment));
        }

        (await GetState(cancel)).Updated = now;

        await dbContext.SaveChangesAsync(cancel);
        await tx.CommitAsync(cancel);
        return toChange.Count;
    }

    private async Task<EngineVersionState> GetState(CancellationToken cancel)
    {
        var state = await dbContext.EngineVersionStates.SingleOrDefaultAsync(cancel);
        if (state == null)
        {
            state = new EngineVersionState();
            dbContext.EngineVersionStates.Add(state);
        }

        return state;
    }

    private Task Lock(CancellationToken cancel)
    {
        return dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({AdvisoryLockId})", cancel);
    }
}
