using HabitTrackerDomain;
using Microsoft.EntityFrameworkCore;

namespace HabitTrackerInfrastructure.SqlServer;

// Koda izstrādē tika izmantots ChatGPT.

internal sealed class SqlServerHabitRepository : IHabitRepository
{
    private readonly HabitDbContext _context;

    public SqlServerHabitRepository(HabitDbContext context)
    {
        _context = context;
    }

    // Nolasa ieradumus kopā ar to izpildes atzīmēm.
    public async Task<List<Habit>> GetAllAsync()
    {
        var records = await _context.Habits
            .Include(record => record.Completions)
            .AsNoTracking()
            .ToListAsync();

        var habits = new List<Habit>();

        foreach (var record in records)
        {
            // Pārveido datubāzes ierakstus par domēna objektiem.
            var completions = record.Completions.Select(completion =>
                new HabitCompletion(completion.ID, completion.HabitID, completion.Date));

            var habit = Habit.Restore(
                record.ID,
                record.UserID,
                record.Name,
                record.Description,
                record.Frequency,
                record.CreatedTime,
                record.UpdatedTime,
                record.IsArchived,
                completions,
                record.ScheduledDays);

            habits.Add(habit);
        }

        return habits;
    }

    // Saglabā jaunu ieradumu vai atjaunina esošu ierakstu.
    public async Task SaveAsync(Habit habit)
    {
        var record = await _context.Habits
            .Include(item => item.Completions)
            .SingleOrDefaultAsync(item => item.ID == habit.ID);

        if (record is null)
        {
            record = new HabitRecord
            {
                ID = habit.ID,
                UserID = habit.UserID,
                Name = habit.Name,
                CreatedTime = habit.CreatedTime
            };

            _context.Habits.Add(record);
        }

        record.Name = habit.Name;
        record.Description = habit.Description;
        record.Frequency = habit.Frequency;
        record.ScheduledDays = habit.ScheduledDays.ToList();
        record.IsArchived = habit.isArchived;
        record.UpdatedTime = habit.UpdatedTime;

        // Pievieno tikai tās izpildes atzīmes, kuru vēl nav datubāzē.
        foreach (var completion in habit.Completions)
        {
            if (record.Completions.Any(item => item.Date == completion.Date))
            {
                continue;
            }

            record.Completions.Add(new HabitCompletionRecord
            {
                ID = completion.ID,
                HabitID = habit.ID,
                Date = completion.Date
            });
        }

        await _context.SaveChangesAsync();
    }
}