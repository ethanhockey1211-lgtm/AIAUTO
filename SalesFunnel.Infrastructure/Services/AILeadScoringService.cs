using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Interfaces;

namespace SalesFunnel.Infrastructure.Services;

/// <summary>
/// Scores leads using Claude (claude-sonnet-4-6) via the Anthropic Messages API.
/// Scores 0-100. Provides rationale and recommended next action.
/// </summary>
public class AILeadScoringService : IAILeadScoringService
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly ILogger<AILeadScoringService> _logger;

    private const string Model = "claude-sonnet-4-6";
    private const string ApiUrl = "https://api.anthropic.com/v1/messages";

    public AILeadScoringService(IHttpClientFactory httpFactory, IConfiguration config,
        ILogger<AILeadScoringService> logger)
    {
        _http = httpFactory.CreateClient("Anthropic");
        _apiKey = config["Anthropic:ApiKey"]
            ?? throw new InvalidOperationException("Anthropic:ApiKey is not configured.");
        _logger = logger;
    }

    public async Task<LeadScoringResult> ScoreLeadAsync(Lead lead, CancellationToken ct = default)
    {
        var prompt = BuildPrompt(lead);

        var request = new
        {
            model = Model,
            max_tokens = 512,
            messages = new[]
            {
                new { role = "user", content = prompt }
            }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, ApiUrl);
        req.Headers.Add("x-api-key", _apiKey);
        req.Headers.Add("anthropic-version", "2023-06-01");
        req.Content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");

        var response = await _http.SendAsync(req, ct);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("Anthropic API error: {Status} {Body}", response.StatusCode, err);
            return new LeadScoringResult(0, "AI scoring unavailable.", "Manual review required.");
        }

        var json = await response.Content.ReadFromJsonAsync<JsonDocument>(ct);
        var text = json!.RootElement
                        .GetProperty("content")[0]
                        .GetProperty("text")
                        .GetString() ?? string.Empty;

        return ParseResult(text);
    }

    private static string BuildPrompt(Lead lead) => $"""
        You are a sales qualification expert. Score the following lead from 0 to 100
        based on their conversion likelihood, then provide a brief rationale and a
        specific recommended next action for the sales team.

        Lead data:
        - Name: {lead.FullName}
        - Company: {lead.CompanyName ?? "Unknown"}
        - Industry: {lead.Industry}
        - Source: {lead.Source ?? "Unknown"}
        - Current Status: {lead.Status}
        - Notes: {lead.Notes ?? "None"}

        Respond in this EXACT JSON format (no extra text):
        {{
          "score": <0-100 integer>,
          "rationale": "<1-2 sentence explanation>",
          "recommended_action": "<specific next step>"
        }}
        """;

    private static LeadScoringResult ParseResult(string text)
    {
        try
        {
            // Extract JSON block if wrapped in markdown code fences
            var start = text.IndexOf('{');
            var end   = text.LastIndexOf('}');
            if (start >= 0 && end > start)
                text = text[start..(end + 1)];

            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            return new LeadScoringResult(
                root.GetProperty("score").GetInt32(),
                root.GetProperty("rationale").GetString() ?? string.Empty,
                root.GetProperty("recommended_action").GetString() ?? string.Empty);
        }
        catch
        {
            return new LeadScoringResult(50, "Could not parse AI response.", "Follow up manually.");
        }
    }
}
