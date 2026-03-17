using Hangfire;
using Hangfire.MemoryStorage;
using Microsoft.EntityFrameworkCore;
using Serilog;
using SalesFunnel.API.BackgroundJobs;
using SalesFunnel.Infrastructure;
using SalesFunnel.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// ─── Serilog ─────────────────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/salesfunnel-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// ─── Infrastructure + Repositories + Services ────────────────────────────────
builder.Services.AddInfrastructure(builder.Configuration);

// ─── Hangfire ─────────────────────────────────────────────────────────────────
// Uses in-memory storage by default (free). Swap to SQL Server / Postgres for prod.
builder.Services.AddHangfire(config =>
    config.UseMemoryStorage());
builder.Services.AddHangfireServer();

// ─── Controllers + Swagger ───────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title   = "Sales Funnel Automation API",
        Version = "v1",
        Description = "AI-powered lead management and automated follow-up sequences."
    });
});

// ─── CORS (allow all for dev) ─────────────────────────────────────────────────
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

// ─── Auto-migrate on startup ──────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();  // replace with db.Database.Migrate() when using EF migrations
}

// ─── Middleware ───────────────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Sales Funnel API v1"));
}

app.UseSerilogRequestLogging();
app.UseCors();
app.UseAuthorization();
app.MapControllers();

// ─── Hangfire Dashboard (restrict in prod with auth filter) ──────────────────
app.UseHangfireDashboard("/hangfire");

// ─── Register Recurring Jobs ─────────────────────────────────────────────────
SequenceProcessorJob.Register();

app.Run();
