using Hangfire;
using SalesFunnel.Core.Interfaces;

namespace SalesFunnel.API.BackgroundJobs;

/// <summary>
/// Hangfire recurring job: fires every 15 minutes to process due follow-up steps.
/// </summary>
public class SequenceProcessorJob
{
    private readonly ISequenceEngine _engine;
    private readonly ILogger<SequenceProcessorJob> _logger;

    public SequenceProcessorJob(ISequenceEngine engine, ILogger<SequenceProcessorJob> logger)
    {
        _engine = engine;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 2)]
    public async Task ExecuteAsync()
    {
        _logger.LogInformation("[SequenceProcessorJob] Starting at {Time}", DateTime.UtcNow);
        await _engine.ProcessDueFollowUpsAsync();
        _logger.LogInformation("[SequenceProcessorJob] Completed at {Time}", DateTime.UtcNow);
    }

    /// <summary>
    /// Register the recurring job. Call this at startup.
    /// </summary>
    public static void Register()
    {
        RecurringJob.AddOrUpdate<SequenceProcessorJob>(
            "process-sequences",
            job => job.ExecuteAsync(),
            "*/15 * * * *");   // every 15 minutes
    }
}
