using SalesFunnel.Core.Entities;

namespace SalesFunnel.Core.Interfaces;

public interface ISequenceEngine
{
    /// <summary>
    /// Enroll a new lead into a campaign's sequence. Sends step 1 immediately.
    /// </summary>
    Task EnrollLeadAsync(Guid leadId, Guid campaignId, CancellationToken ct = default);

    /// <summary>
    /// Process all leads whose next follow-up time is now due.
    /// Intended to be called by the background scheduler every 15 minutes.
    /// </summary>
    Task ProcessDueFollowUpsAsync(CancellationToken ct = default);

    /// <summary>
    /// Called when a lead replies (email webhook, SMS reply, etc.).
    /// Stops automated sequence and marks lead as Contacted.
    /// </summary>
    Task HandleLeadReplyAsync(Guid leadId, string replyText, CancellationToken ct = default);
}
