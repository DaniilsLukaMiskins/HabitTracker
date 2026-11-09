using HabitTrackerDomain;
using HabitTrackerTestData;

// Koda izstrādē tika izmantots ChatGPT.
// Glabā ieradumus servera atmiņā un sākumā ielādē testa datus.

namespace HabitTrackerInfrastructure;

public sealed class InMemoryHabitRepository : IHabitRepository
{
    private readonly object _sync = new();
    private readonly Dictionary<string, Habit> _habits;

    public InMemoryHabitRepository()
    {
        _habits = new TestDataFactory().CreateTestData()
            .ToDictionary(habit => habit.ID);
    }

    public Task<List<Habit>> GetAllAsync()
    {
        lock (_sync)
        {
            return Task.FromResult(_habits.Values.Select(CopyHabit).ToList());
        }
    }

    public Task SaveAsync(Habit habit)
    {
        lock (_sync)
        {
            _habits[habit.ID] = CopyHabit(habit);
        }

        return Task.CompletedTask;
    }

    private static Habit CopyHabit(Habit habit) // Veido kopiju, lai izmaiņas glabātuvē nonāktu tikai pēc SaveAsync izsaukšanas.
    {
        return Habit.Restore(
            habit.ID,
            habit.UserID,
            habit.Name,
            habit.Description,
            habit.Frequency,
            habit.CreatedTime,
            habit.UpdatedTime,
            habit.isArchived,
            habit.Completions,
            habit.ScheduledDays);
    }
}