using System.Configuration;
using Microsoft.EntityFrameworkCore;

namespace HabitTrackerInfrastructure.SqlServer;

// Koda izstrādē tika izmantots ChatGPT.

// Nodrošina piekļuvi ieradumu datubāzei ar EF Core.
internal sealed class HabitDbContext : DbContext
{
    public HabitDbContext(DbContextOptions<HabitDbContext> options)
        : base(options)
    {
    }

    // Caur šīm kopām EF Core nolasa un saglabā tabulu ierakstus.
    public DbSet<HabitRecord> Habits { get; set; } = null!;
    public DbSet<HabitCompletionRecord> HabitCompletions { get; set; } = null!;

    // Norāda, ka konteksts izmanto SQL Server.
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        string connectionString = ReadConnectionString();
        optionsBuilder.UseSqlServer(connectionString);
    }

    // Nolasa savienojuma virkni no App.config, kas atrodas blakus bibliotēkai.
    private static string ReadConnectionString()
    {
        var configPath = Path.Join(
            Path.GetDirectoryName(typeof(HabitDbContext).Assembly.Location),
            "App.config");

        var config = ConfigurationManager.OpenMappedExeConfiguration(
            new ExeConfigurationFileMap { ExeConfigFilename = configPath },
            ConfigurationUserLevel.None);

        return config.ConnectionStrings
            .ConnectionStrings["HabitDbContext"]?.ConnectionString
            ?? throw new InvalidOperationException(
                "App.config failā nav norādīta HabitDbContext savienojuma virkne.");
    }
}