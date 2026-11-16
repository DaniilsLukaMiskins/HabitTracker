using Microsoft.Extensions.DependencyInjection;
using HabitTrackerDomain;

namespace HabitTrackerInfrastructure.SqlServer;

// Koda izstrādē tika izmantots ChatGPT.

public static class HabitDatabaseRegistration
{
    // Reģistrē datubāzes kontekstu, lai API to varētu izmantot.
    public static void AddHabitDatabase(this IServiceCollection services)
    {
        services.AddDbContext<HabitDbContext>();
        // API pieprasījumos izmanto SQL Server repozitoriju.
        services.AddScoped<IHabitRepository, SqlServerHabitRepository>();
    }
}