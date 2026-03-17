using Hangfire;
using Hangfire.MemoryStorage;
using Hangfire.PostgreSql;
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

// ─── Infrastructure ───────────────────────────────────────────────────────────
builder.Services.AddInfrastructure(builder.Configuration);

// ─── Hangfire ─────────────────────────────────────────────────────────────────
// Uses PostgreSQL when a Postgres connection string is provided; falls back to
// in-memory storage for local dev with SQLite.
var hangfireConn = builder.Configuration.GetConnectionString("Hangfire")
                ?? builder.Configuration.GetConnectionString("Default")
                ?? string.Empty;

builder.Services.AddHangfire(cfg =>
{
    if (hangfireConn.StartsWith("Host=", StringComparison.OrdinalIgnoreCase))
        cfg.UsePostgreSqlStorage(o => o.UseNpgsqlConnection(hangfireConn));
    else
        cfg.UseMemoryStorage();
});
builder.Services.AddHangfireServer();

// ─── Controllers + Swagger ───────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title       = "Sales Funnel Automation API",
        Version     = "v1",
        Description = "AI-powered lead management, multi-channel sequences, and calendar integrations."
    });
});

// ─── CORS ─────────────────────────────────────────────────────────────────────
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

// ─── Auto-migrate on startup ──────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// ─── Middleware ───────────────────────────────────────────────────────────────
app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Sales Funnel API v1"));

app.UseSerilogRequestLogging();
app.UseCors();
app.UseAuthorization();
app.MapControllers();
app.UseHangfireDashboard("/hangfire");

SequenceProcessorJob.Register();

app.Run();
