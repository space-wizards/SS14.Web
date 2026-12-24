#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SS14.Auth.Shared.Data;
using SS14.Auth.Shared.EngineVersions;

namespace SS14.Web.Areas.Admin.Pages.EngineVersions;

public sealed class Index(
    ApplicationDbContext dbContext,
    EngineVersionManager versionManager,
    ILogger<Index> logger) : PageModel
{
    // Must stay below ASP.NET Core's limit of 1024 form values, as every row has a checkbox.
    private const int MaxShown = 250;
    private const int MaxBatchesShown = 10;

    public List<EngineVersion> Versions { get; private set; } = new();
    public int TotalMatches { get; private set; }
    public EngineVersionState? State { get; private set; }
    public List<RevocationBatch> Batches { get; private set; } = new();

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }

    /// <summary>
    /// Only show versions from this batch, see <see cref="RevocationBatch.Id"/>.
    /// </summary>
    [BindProperty(SupportsGet = true)] public long? Batch { get; set; }

    public async Task OnGetAsync()
    {
        State = await dbContext.EngineVersionStates.AsNoTracking().SingleOrDefaultAsync();

        var search = Search?.Trim() ?? "";
        var versions = await dbContext.EngineVersions.AsNoTracking().ToListAsync();

        Batches = versions
            .Where(v => v is { Revoked: true, RevokedAt: not null })
            .GroupBy(v => v.RevokedAt!.Value)
            .OrderByDescending(g => g.Key)
            .Take(MaxBatchesShown)
            .Select(g => new RevocationBatch(g.Key, g.Count(), g.Select(v => v.Comment).Distinct().ToArray()))
            .ToList();

        var matches = versions
            .Where(v => Batch == null || (v.Revoked && v.RevokedAt?.Ticks == Batch))
            .Where(v => v.Version.StartsWith(search, StringComparison.OrdinalIgnoreCase)
                        || (search != "" && v.Comment.Contains(search, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        TotalMatches = matches.Count;
        Versions = matches
            .OrderByDescending(v => ParseVersion(v.Version))
            .ThenBy(v => v.Version, StringComparer.Ordinal)
            .Take(MaxShown)
            .ToList();
    }

    public async Task<IActionResult> OnPostCommentAsync(string[] selected, string? comment)
    {
        comment = comment?.Trim() ?? "";

        if (selected.Length == 0)
        {
            TempData["StatusMessage"] = "Error: no versions selected";
        }
        else if (comment.Length > EngineVersion.MaxCommentLength)
        {
            TempData["StatusMessage"] = $"Error: comment is longer than {EngineVersion.MaxCommentLength} characters";
        }
        else
        {
            var changed = await versionManager.SetComment(selected, comment);
            logger.LogInformation("{Admin} set engine version comment on {Versions} to {Comment}",
                User.Identity?.Name, selected, comment);
            TempData["StatusMessage"] = $"Changed the comment of {changed} version(s)";
        }

        return RedirectToPage(new { Search, Batch });
    }

    public async Task<IActionResult> OnPostBatchCommentAsync(long batchId, string? comment, bool overwrite)
    {
        comment = comment?.Trim() ?? "";

        if (batchId <= 0 || batchId > DateTime.MaxValue.Ticks)
        {
            return BadRequest();
        }

        if (comment.Length > EngineVersion.MaxCommentLength)
        {
            TempData["StatusMessage"] = $"Error: comment is longer than {EngineVersion.MaxCommentLength} characters";
        }
        else if (comment == "" && !overwrite)
        {
            TempData["StatusMessage"] = "Error: check \"Overwrite existing\" to remove comments";
        }
        else
        {
            var revokedAt = new DateTime(batchId, DateTimeKind.Utc);
            var changed = await versionManager.SetBatchComment(revokedAt, comment, overwrite);
            logger.LogInformation(
                "{Admin} set engine version comment on revocation batch {RevokedAt} to {Comment} ({Changed} changed, overwrite: {Overwrite})",
                User.Identity?.Name, revokedAt, comment, changed, overwrite);
            TempData["StatusMessage"] = $"Changed the comment of {changed} version(s)";
        }

        return RedirectToPage(new { Search, Batch });
    }

    private static Version ParseVersion(string version)
    {
        // Strip suffixes like "264.0.0-fix-physics".
        return Version.TryParse(version.Split('-')[0], out var parsed) ? parsed : new Version(0, 0);
    }

    /// <summary>
    /// Versions that were revoked by the same manifest update.
    /// </summary>
    public sealed record RevocationBatch(DateTime RevokedAt, int Count, string[] Comments)
    {
        // Ticks, so that no precision is lost when passing it through the browser.
        public long Id => RevokedAt.Ticks;

        /// <summary>
        /// The comment shared by all versions, or null if they differ.
        /// </summary>
        public string? SharedComment => Comments.Length == 1 ? Comments[0] : null;
    }
}
