using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SS14.Auth.Feeds;
using SS14.Auth.Shared.Data;

namespace SS14.Auth.EngineVersions;

/// <summary>
/// Keeps the signed engine version list in memory, so that requests (especially logins) never have to wait for it.
/// </summary>
public sealed class EngineVersionCache(
    IServiceScopeFactory scopeFactory,
    IOptions<EngineVersionOptions> options,
    ILogger<EngineVersionCache> logger) : BackgroundService
{
    // Picks up changes made by other auth instances and the admin UI.
    private static readonly TimeSpan ReloadInterval = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _reloadSemaphore = new(1);
    private ECDsa? _key;
    private DateTime _loadedUpdated;
    private DateTime _loadedChecked;

    private volatile EngineVersionDocument? _document;
    private volatile EngineVersionDocument? _feed;

    /// <summary>
    /// The current list. Null if it isn't available (yet), or if no signing key is configured.
    /// </summary>
    public EngineVersionDocument? Document => _document;

    /// <summary>
    /// RSS feed of revocations. Available under the same conditions as <see cref="Document"/>.
    /// </summary>
    public EngineVersionDocument? Feed => _feed;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrEmpty(options.Value.SigningKeyPath))
        {
            logger.LogWarning("No signing key configured for engine versions, they will not be served");
            return;
        }

        using var timer = new PeriodicTimer(ReloadInterval);
        try
        {
            do
            {
                try
                {
                    await Reload(stoppingToken);
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    logger.LogError(e, "Failed to load engine versions");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down.
        }
    }

    public async Task Reload(CancellationToken cancel)
    {
        if (string.IsNullOrEmpty(options.Value.SigningKeyPath))
            return;

        await _reloadSemaphore.WaitAsync(cancel);
        try
        {
            _key ??= LoadKey(options.Value.SigningKeyPath);

            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var state = await db.EngineVersionStates.AsNoTracking().SingleOrDefaultAsync(cancel);
            // Checked is only set by a manifest import. Without one we know nothing, so don't publish an empty list.
            if (state == null || state.Checked == default)
                return;

            if (_document != null && state.Updated == _loadedUpdated && state.Checked == _loadedChecked)
                return;

            var versions = await db.EngineVersions.AsNoTracking().ToListAsync(cancel);
            var feedItems = await db.FeedItems.AsNoTracking()
                .Where(i => i.Feed == FeedNames.Engine)
                .OrderByDescending(i => i.Time)
                .ThenBy(i => i.Id)
                .Take(RssFeed.MaxItems)
                .ToListAsync(cancel);

            // Create both before publishing either, so that they always match.
            var document = EngineVersionDocument.CreateList(versions, state, _key);
            var feed = EngineVersionDocument.CreateFeed(feedItems, state, options.Value, _key);
            _document = document;
            _feed = feed;
            _loadedUpdated = state.Updated;
            _loadedChecked = state.Checked;

            logger.LogDebug("Loaded {Count} engine versions, {Secure} secure",
                versions.Count, versions.Count(v => !v.Revoked));
        }
        finally
        {
            _reloadSemaphore.Release();
        }
    }

    private static ECDsa LoadKey(string path)
    {
        var key = ECDsa.Create();
        key.ImportFromPem(File.ReadAllText(path));
        return key;
    }

    public override void Dispose()
    {
        base.Dispose();
        _key?.Dispose();
        _reloadSemaphore.Dispose();
    }
}
