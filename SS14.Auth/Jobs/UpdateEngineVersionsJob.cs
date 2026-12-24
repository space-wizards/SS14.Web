using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Quartz;
using SS14.Auth.EngineVersions;

namespace SS14.Auth.Jobs;

public sealed class UpdateEngineVersionsJob(EngineManifestUpdater updater, ILogger<UpdateEngineVersionsJob> logger) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        try
        {
            await updater.Update(context.CancellationToken);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Failed to update engine versions");
        }
    }
}
