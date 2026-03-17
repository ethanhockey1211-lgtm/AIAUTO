# Sales Funnel Automation — C# / ASP.NET Core 8

AI-powered lead management and automated multi-channel follow-up sequences.

## Architecture

```
SalesFunnelAutomation.sln
├── SalesFunnel.Core            # Domain entities, enums, interfaces (no dependencies)
├── SalesFunnel.Infrastructure  # EF Core, repositories, email/SMS/AI services
└── SalesFunnel.API             # ASP.NET Core 8 Web API, Hangfire, Swagger
```

## Features

| Feature | Detail |
|---|---|
| **Lead Management** | Create, score, tag, status-track leads |
| **Campaign Builder** | Multi-step sequences (Email + SMS) with configurable delays |
| **AI Lead Scoring** | Claude claude-sonnet-4-6 scores leads 0–100 with rationale & next action |
| **Sequence Engine** | Automated follow-up halts when lead replies (webhook-triggered) |
| **Background Jobs** | Hangfire processes due follow-ups every 15 minutes |
| **Analytics** | Pipeline summary, campaign performance, activity breakdown |
| **Webhooks** | `/api/leads/webhooks/reply` for inbound email/SMS reply detection |

## Cost-Efficient Hosting Stack

| Component | Service | Est. Monthly Cost |
|---|---|---|
| App Server | Fly.io (1 shared CPU, 256 MB) | **Free tier / ~$3** |
| Database | SQLite on volume (dev) → Turso (prod) | **Free–$9** |
| Email | SendGrid Free tier (100/day) | **$0** |
| SMS | Twilio Pay-as-you-go (~$0.0079/msg) | **Usage-based** |
| AI Scoring | Anthropic API (claude-sonnet-4-6) | **Usage-based** |
| Background Jobs | Hangfire in-process (no extra server) | **$0** |

**Estimated baseline: ~$3–12/month** for a fully operational system.

## Quick Start (Docker)

```bash
cp .env.example .env
# Fill in your API keys in .env

docker compose up -d
```

API available at `http://localhost:8080`
Swagger UI: `http://localhost:8080/swagger`
Hangfire Dashboard: `http://localhost:8080/hangfire`

## Quick Start (local dev)

```bash
cd SalesFunnel.API
dotnet run
```

## Key API Endpoints

### Leads
```
POST   /api/leads                          # Create lead (optionally enroll in campaign)
GET    /api/leads                          # List all leads
GET    /api/leads/{id}                     # Get lead with activity history
PATCH  /api/leads/{id}/status             # Update status
POST   /api/leads/{id}/enroll/{campaignId} # Enroll in campaign
POST   /api/leads/{id}/score              # Trigger AI scoring
POST   /api/leads/{id}/optout             # Opt out of automation
POST   /api/leads/webhooks/reply          # Inbound reply webhook
```

### Campaigns
```
POST   /api/campaigns          # Create campaign + sequence steps
GET    /api/campaigns          # List active campaigns
GET    /api/campaigns/{id}     # Get campaign with steps
PATCH  /api/campaigns/{id}/deactivate
```

### Appointments
```
POST   /api/appointments              # Book appointment
GET    /api/appointments/upcoming     # Next 7 days
PATCH  /api/appointments/{id}/confirm
PATCH  /api/appointments/{id}/complete
PATCH  /api/appointments/{id}/cancel
```

### Analytics
```
GET    /api/analytics/pipeline     # Status/score breakdown + conversion rates
GET    /api/analytics/campaigns    # Per-campaign booking and win rates
GET    /api/analytics/activity     # Activity breakdown (last N days)
```

## Sequence Template Variables

Use `{{Variable}}` in your step templates:

| Variable | Value |
|---|---|
| `{{FirstName}}` | Lead's first name |
| `{{FullName}}` | Full name |
| `{{CompanyName}}` | Company name |
| `{{Industry}}` | Industry label |

## Example Campaign Payload

```json
{
  "name": "Insurance Leads — 5-Step",
  "targetIndustry": 0,
  "steps": [
    {
      "stepOrder": 1, "channel": 0, "delayHours": 0,
      "subject": "Quick question about your coverage, {{FirstName}}",
      "bodyTemplate": "<p>Hi {{FirstName}}, I noticed you were looking into coverage options. I have a few ideas that could save {{CompanyName}} significant money. Worth a 15-minute chat?</p>"
    },
    {
      "stepOrder": 2, "channel": 1, "delayHours": 24,
      "subject": "SMS Follow-up",
      "bodyTemplate": "Hi {{FirstName}}, just following up on my email. Happy to answer any questions — reply here or book at [link]."
    },
    {
      "stepOrder": 3, "channel": 0, "delayHours": 72,
      "subject": "Still thinking it over, {{FirstName}}?",
      "bodyTemplate": "<p>No pressure — just wanted to make sure my earlier email didn't get buried. Here's a quick 15-min slot if now works: [calendar link]</p>"
    }
  ]
}
```
