using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using SS14.Auth.EngineVersions;

namespace SS14.Auth.Controllers;

/// <summary>
/// Publishes which RobustToolbox versions are secure and which have been revoked.
/// </summary>
[ApiController]
[Route("/api/engine")]
public sealed class EngineApiController(
    EngineVersionCache cache,
    IOptions<EngineVersionOptions> options,
    ILogger<EngineApiController> logger) : ControllerBase
{
    public const string SignatureHeader = "SS14-Signature";

    /// <summary>
    /// Get the engine version list. The signature header is over the exact bytes of the response body.
    /// </summary>
    [HttpGet("versions")]
    public IActionResult GetVersions() => SendDocument(cache.Document, "application/json");

    /// <summary>
    /// RSS feed of revocations.
    /// </summary>
    [HttpGet("revocations.rss")]
    public IActionResult GetRevocationFeed() => SendDocument(cache.Feed, "application/rss+xml; charset=utf-8");

    private IActionResult SendDocument(EngineVersionDocument? document, string contentType)
    {
        if (document == null)
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        Response.Headers[SignatureHeader] = document.Signature;
        Response.Headers.CacheControl = "public, max-age=60";

        // Handles If-None-Match for us :3
        return File(document.Body, contentType, null, new EntityTagHeaderValue(document.ETag));
    }

    /// <summary>
    /// Used by the build server to tell us that the manifest changed.
    /// By design does not take in any data, I don't trust it >:(
    /// </summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromServices] EngineManifestUpdater updater, CancellationToken cancel)
    {
        if (!IsRefreshAuthorized())
            return Unauthorized();

        try
        {
            await updater.Update(cancel);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or InvalidDataException
                                      or TaskCanceledException { InnerException: TimeoutException })
        {
            logger.LogError(e, "Failed to fetch engine manifest");
            return StatusCode(StatusCodes.Status502BadGateway);
        }

        return NoContent();
    }

    private bool IsRefreshAuthorized()
    {
        var token = options.Value.RefreshToken;
        if (string.IsNullOrEmpty(token))
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(Request.Headers.Authorization.ToString()),
            Encoding.UTF8.GetBytes($"Bearer {token}"));
    }
}
