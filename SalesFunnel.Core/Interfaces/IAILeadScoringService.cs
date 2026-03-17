using SalesFunnel.Core.Entities;

namespace SalesFunnel.Core.Interfaces;

public record LeadScoringResult(int Score, string Rationale, string RecommendedAction);

public interface IAILeadScoringService
{
    /// <summary>
    /// Uses Claude AI to score a lead 0-100 and provide a recommended next action.
    /// </summary>
    Task<LeadScoringResult> ScoreLeadAsync(Lead lead, CancellationToken ct = default);
}
