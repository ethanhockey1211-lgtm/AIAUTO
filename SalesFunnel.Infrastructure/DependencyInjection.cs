using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SalesFunnel.Core.Interfaces;
using SalesFunnel.Infrastructure.Data;
using SalesFunnel.Infrastructure.Repositories;
using SalesFunnel.Infrastructure.Services;

namespace SalesFunnel.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config)
    {
        var connStr = config.GetConnectionString("Default") ?? "Data Source=salesfunnel.db";

        // Auto-detect provider: Postgres if connection string starts with "Host="
        services.AddDbContext<AppDbContext>(opts =>
        {
            if (connStr.StartsWith("Host=", StringComparison.OrdinalIgnoreCase))
                opts.UseNpgsql(connStr);
            else
                opts.UseSqlite(connStr);
        });

        // Repositories
        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<ICampaignRepository, CampaignRepository>();
        services.AddScoped<ILeadActivityRepository, LeadActivityRepository>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();

        // Services
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<ISmsService, SmsService>();
        services.AddScoped<IVoiceCallService, VoiceCallService>();
        services.AddScoped<IAILeadScoringService, AILeadScoringService>();
        services.AddScoped<ISequenceEngine, SequenceEngine>();

        // HTTP client for Anthropic
        services.AddHttpClient("Anthropic", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return services;
    }
}
