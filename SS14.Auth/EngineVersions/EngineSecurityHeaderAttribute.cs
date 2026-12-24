using System;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace SS14.Auth.EngineVersions;

/// <summary>
/// Points launchers to the engine version list through a response header.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class EngineSecurityHeaderAttribute : ActionFilterAttribute
{
    public const string HeaderName = "SS14-Engine-Security";

    public override void OnResultExecuting(ResultExecutingContext context)
    {
        var services = context.HttpContext.RequestServices;
        if (services.GetRequiredService<EngineVersionCache>().Document is not { } document)
            return;

        var url = services.GetRequiredService<IOptions<EngineVersionOptions>>().Value.PublicUrl;
        var updated = document.Updated.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        context.HttpContext.Response.Headers[HeaderName] = $"<{url}>; updated=\"{updated}\"";
    }
}
