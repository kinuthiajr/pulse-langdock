// Pulse.Core/Extensions/CoreServiceCollectionExtensions.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pulse.Core.Governance;
using Pulse.Core.Ingestion;
using Pulse.Core.Persistence;
using Pulse.Core.TriageAndDrift;

namespace Pulse.Core.Extensions;

public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddPulseCore(this IServiceCollection services, IConfiguration configuration)
    {
        var useSqlite = configuration.GetValue("Persistence:UseSqlite", false);
        var connectionString = configuration.GetConnectionString("PulseSqlite") ?? "Data Source=pulse.db";

        if (useSqlite)
        {
            services.AddDbContextFactory<PulseDbContext>(options =>
                options.UseSqlite(connectionString));
            services.AddSingleton<SqlitePulseStore>();
            services.AddSingleton<IPulseStore>(sp => sp.GetRequiredService<SqlitePulseStore>());
        }
        else
        {
            services.AddSingleton<InMemoryPulseStore>();
            services.AddSingleton<IPulseStore>(sp => sp.GetRequiredService<InMemoryPulseStore>());
        }

        services.AddSingleton<IngestionService>();
        services.AddSingleton<DriftEngine>();
        services.AddSingleton<PatchService>();
        services.AddSingleton<WorkspaceSyncService>();
        services.AddSingleton<SemanticRouter>();
        return services;
    }
}