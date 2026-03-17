using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.AspNetCore.Mvc;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Enums;
using SalesFunnel.Core.Interfaces;

namespace SalesFunnel.API.Controllers;

/// <summary>
/// Bulk lead import via CSV file upload.
///
/// Expected columns (case-insensitive, order-independent):
///   FirstName, LastName, Email, Phone, CompanyName, Industry, Source, Notes
///
/// POST /api/import/leads?campaignId=<optional-guid>
/// Content-Type: multipart/form-data  (field name: "file")
/// </summary>
[ApiController]
[Route("api/import")]
public class ImportController : ControllerBase
{
    private readonly ILeadRepository _leads;
    private readonly ISequenceEngine _engine;
    private readonly ILogger<ImportController> _logger;

    public ImportController(ILeadRepository leads, ISequenceEngine engine, ILogger<ImportController> logger)
    {
        _leads = leads;
        _engine = engine;
        _logger = logger;
    }

    [HttpPost("leads")]
    [RequestSizeLimit(10 * 1024 * 1024)]  // 10 MB
    public async Task<IActionResult> ImportLeads(
        IFormFile file,
        [FromQuery] Guid? campaignId,
        CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded.");

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Only .csv files are accepted.");

        var results = new ImportResult();

        var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated   = null,
            MissingFieldFound = null,
            PrepareHeaderForMatch = args => args.Header.Trim().ToLowerInvariant()
        };

        using var reader = new StreamReader(file.OpenReadStream());
        using var csv    = new CsvReader(reader, csvConfig);

        await csv.ReadAsync();
        csv.ReadHeader();

        while (await csv.ReadAsync())
        {
            results.Total++;
            var row = new CsvLeadRow
            {
                FirstName   = csv.GetField("firstname")   ?? string.Empty,
                LastName    = csv.GetField("lastname")    ?? string.Empty,
                Email       = (csv.GetField("email")      ?? string.Empty).Trim().ToLower(),
                Phone       = csv.GetField("phone")       ?? string.Empty,
                CompanyName = csv.GetField("companyname") ?? null,
                IndustryRaw = csv.GetField("industry")    ?? string.Empty,
                Source      = csv.GetField("source")      ?? null,
                Notes       = csv.GetField("notes")       ?? null,
            };

            if (string.IsNullOrWhiteSpace(row.Email) || string.IsNullOrWhiteSpace(row.FirstName))
            {
                results.Errors.Add($"Row {results.Total}: FirstName and Email are required.");
                continue;
            }

            if (await _leads.GetByEmailAsync(row.Email, ct) != null)
            {
                results.Skipped++;
                continue;
            }

            var lead = new Lead
            {
                FirstName   = row.FirstName,
                LastName    = row.LastName,
                Email       = row.Email,
                Phone       = row.Phone,
                CompanyName = row.CompanyName,
                Industry    = ParseIndustry(row.IndustryRaw),
                Source      = row.Source,
                Notes       = row.Notes
            };

            try
            {
                await _leads.AddAsync(lead, ct);
                results.Created++;

                if (campaignId.HasValue)
                {
                    await _engine.EnrollLeadAsync(lead.Id, campaignId.Value, ct);
                    results.Enrolled++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to import lead {Email}", row.Email);
                results.Errors.Add($"Row {results.Total} ({row.Email}): {ex.Message}");
            }
        }

        return Ok(results);
    }

    // GET /api/import/template  — download a blank CSV template
    [HttpGet("template")]
    public IActionResult DownloadTemplate()
    {
        const string csv = "FirstName,LastName,Email,Phone,CompanyName,Industry,Source,Notes\r\n" +
                           "John,Doe,john@example.com,+15551234567,Acme Corp,Insurance,Facebook Ad,\r\n";
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "leads_template.csv");
    }

    private static Industry ParseIndustry(string raw) =>
        Enum.TryParse<Industry>(raw.Replace(" ", ""), ignoreCase: true, out var val) ? val : Industry.Other;

    private sealed class CsvLeadRow
    {
        public string FirstName   { get; set; } = string.Empty;
        public string LastName    { get; set; } = string.Empty;
        public string Email       { get; set; } = string.Empty;
        public string Phone       { get; set; } = string.Empty;
        public string? CompanyName { get; set; }
        public string IndustryRaw { get; set; } = string.Empty;
        public string? Source     { get; set; }
        public string? Notes      { get; set; }
    }

    public sealed class ImportResult
    {
        public int Total   { get; set; }
        public int Created { get; set; }
        public int Skipped { get; set; }  // duplicate email
        public int Enrolled { get; set; }
        public List<string> Errors { get; set; } = new();
    }
}
