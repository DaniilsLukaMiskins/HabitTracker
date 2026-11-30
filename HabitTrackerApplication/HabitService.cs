using HabitTrackerDomain;
using HabitTrackerShared;

using System.Security.Cryptography;

namespace HabitTrackerApplication;

// Koda izstrādē tika izmantots ChatGPT.
// Apstrādā darbības ar ieradumiem un sagatavo datus API atbildei.
public sealed class HabitService
{
    // Secīgi apstrādā izmaiņas, lai pieprasījumi nepārrakstītu cits cita datus.
    private static readonly SemaphoreSlim WriteLock = new(1, 1);

    private readonly IHabitRepository _repository;

    public HabitService(IHabitRepository repository)
    {
        _repository = repository;
    }

    // Atlasa tikai norādītā lietotāja ieradumus.
    public async Task<List<HabitData>> GetHabitsAsync(string userId)
    {
        List<Habit> habits = await _repository.GetAllAsync();

        return habits
            .Where(habit => habit.UserID == userId)
            .Select(ToData)
            .ToList();
    }

    // Meklē ieradumu pēc ID tikai norādītā lietotāja datos.
    public async Task<HabitData?> GetHabitAsync(string userId, string habitId)
    {
        List<Habit> habits = await _repository.GetAllAsync();
        Habit? habit = habits.FirstOrDefault(item =>
            item.UserID == userId && item.ID == habitId);

        return habit is null ? null : ToData(habit);
    }

    // Atzīmē izpildi norādītajā datumā un atgriež atjaunotos ieraduma datus.
    public async Task<HabitData?> MarkCompletedAsync(
        string userId, string habitId, DateOnly date)
    {
        await WriteLock.WaitAsync();
        try
        {
            List<Habit> habits = await _repository.GetAllAsync();
            Habit? habit = habits.FirstOrDefault(item =>
                item.UserID == userId && item.ID == habitId);

            if (habit is null)
                return null;

            habit.MarkCompleted(RandomNumberGenerator.GetHexString(32), date);
            await _repository.SaveAsync(habit);
            return ToData(habit);
        }
        finally
        {
            WriteLock.Release();
        }
    }

    // Arhivē lietotāja ieradumu, saglabājot tā izpildes vēsturi.
    public async Task<HabitData?> ArchiveAsync(string userId, string habitId)
    {
        await WriteLock.WaitAsync();
        try
        {
            List<Habit> habits = await _repository.GetAllAsync();
            Habit? habit = habits.FirstOrDefault(item =>
                item.UserID == userId && item.ID == habitId);

            if (habit is null)
                return null;

            if (!habit.isArchived)
            {
                habit.SetArchived(true);
                await _repository.SaveAsync(habit);
            }

            return ToData(habit);
        }
        finally
        {
            WriteLock.Release();
        }
    }

    // Izveido ieradumu ar klienta norādīto ID vai ģenerē ID serverī.
    // Koda izstrādē tika izmantots ChatGPT.
    public async Task<HabitData> CreateAsync(string userId, CreateHabitData data)
    {
        HabitFrequency frequency = ParseFrequency(data.Frequency);
        string id = data.ClientGeneratedId ?? RandomNumberGenerator.GetHexString(32);

        // Klienta ID jāsastāv no 32 heksadecimālām rakstzīmēm.
        if (data.ClientGeneratedId is not null)
        {
            if (id.Length != 32 || !id.All(Uri.IsHexDigit))
            {
                throw new ArgumentException("Klienta ieraduma ID nav derīgs.");
            }

            id = id.ToUpperInvariant();
        }

        await WriteLock.WaitAsync();
        try
        {
            // Atkārtots izveides pieprasījums atgriež jau saglabāto ieradumu.
            if (data.ClientGeneratedId is not null)
            {
                var habits = await _repository.GetAllAsync();
                Habit? existing = habits.Find(item =>
                    string.Equals(item.ID, id, StringComparison.OrdinalIgnoreCase));

                if (existing is not null)
                {
                    if (existing.UserID != userId)
                    {
                        throw new HabitStorageException("Ieraduma ID jau tiek izmantots.");
                    }

                    return ToData(existing);
                }
            }

            var habit = new Habit(id, userId, data.Name, data.Description, frequency,
                scheduledDays: data.ScheduledDays);

            await _repository.SaveAsync(habit);
            return ToData(habit);
        }
        finally
        {
            WriteLock.Release();
        }
    }

    // Labo aktīvu ieradumu, saglabājot tā izpildes vēsturi.
    public async Task<HabitData?> UpdateAsync(
        string userId, string habitId, UpdateHabitData data)
    {
        await WriteLock.WaitAsync();
        try
        {
            List<Habit> habits = await _repository.GetAllAsync();
            Habit? habit = habits.FirstOrDefault(item =>
                item.UserID == userId && item.ID == habitId);

            if (habit is null)
                return null;

            if (habit.isArchived)
                throw new InvalidOperationException("Arhivētu ieradumu nevar rediģēt.");

            HabitFrequency frequency = ParseFrequency(data.Frequency);
            habit.Update(data.Name, data.Description, frequency, data.ScheduledDays);
            await _repository.SaveAsync(habit);

            return ToData(habit);
        }
        finally
        {
            WriteLock.Release();
        }
    }

    // Pārbauda, vai pieprasījumā norādīts derīgs ieraduma biežums.
    private static HabitFrequency ParseFrequency(string? value)
    {
        if (!Enum.TryParse<HabitFrequency>(value, out var frequency) ||
            !Enum.IsDefined(frequency))
        {
            throw new ArgumentException("Ieraduma biežums nav derīgs.");
        }

        return frequency;
    }

    // Pārveido domēna objektu un tā izpildes vēsturi koplietojamā datu modelī.
    private static HabitData ToData(Habit habit)
    {
        return new HabitData
        {
            ID = habit.ID,
            UserID = habit.UserID,
            Name = habit.Name,
            Description = habit.Description,
            isArchived = habit.isArchived,
            Frequency = habit.Frequency.ToString(),
            ScheduledDays = habit.ScheduledDays.ToArray(),
            CreatedTime = habit.CreatedTime,
            UpdatedTime = habit.UpdatedTime,
            Completions = habit.Completions.Select(completion =>
                new HabitCompletionData
                {
                    ID = completion.ID,
                    HabitID = completion.HabitID,
                    Date = completion.Date
                }).ToList()
        };
    }
}