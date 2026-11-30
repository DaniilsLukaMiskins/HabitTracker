using System.Security.Cryptography;
using HabitTrackerDomain;
using HabitTrackerShared;
using System.Text.Json;

namespace HabitTrackerMaui.Services;

// Sagatavo ieradumu un saglabā to ierīcē pirms nosūtīšanas uz serveri.
// Koda izstrādē tika izmantots ChatGPT.
public sealed class HabitSyncService(LocalHabitStore store, HabitApiClient apiClient)
{
    private const string CurrentUserId = "user-1";

    // Vienlaikus drīkst darboties tikai viena sinhronizācija.
    private readonly SemaphoreSlim _syncLock = new(1, 1);


    // Ielādē ieradumus, kas saglabāti ierīcē.
    public async Task<List<HabitData>> GetHabitsAsync()
    {
        LocalHabitState state = await store.ReadAsync();
        return state.Habits;
    }


    // Atrod ieradumu ierīcē pēc tā ID.
    public async Task<HabitData> GetHabitAsync(string id)
    {
        LocalHabitState state = await store.ReadAsync();

        return state.Habits.Find(habit => habit.ID == id)
            ?? throw new InvalidOperationException("Ieradums nav atrasts.");
    }

    // Saglabā izpildi ierīcē un pievieno to nosūtīšanas rindai.
    // Koda izstrādē tika izmantots ChatGPT.
    public Task<HabitData> MarkCompletedAsync(string id, DateOnly date)
    {
        return store.ChangeAsync(state =>
        {
            HabitData data = state.Habits.Find(habit => habit.ID == id)
                ?? throw new InvalidOperationException("Ieradums nav atrasts.");

            if (data.isArchived)
            {
                throw new InvalidOperationException("Arhivētu ieradumu nevar atzīmēt kā izpildītu.");
            }

            if (data.Completions.Any(completion => completion.Date == date))
            {
                throw new InvalidOperationException("Šajā datumā izpilde jau ir atzīmēta.");
            }

            data.Completions.Add(new HabitCompletionData
            {
                ID = RandomNumberGenerator.GetHexString(32),
                HabitID = id,
                Date = date
            });

            data.UpdatedTime = DateTime.Now;
            state.Pending.Add(new PendingHabitChange(HabitChangeKind.Complete, id, Date: date));

            return (data, true);
        });
    }

    public Task<HabitData> CreateAsync(CreateHabitData data)
    {
        if (!Enum.TryParse<HabitFrequency>(data.Frequency, out var frequency) ||
            !Enum.IsDefined(frequency))
        {
            throw new ArgumentException("Ieraduma biežums nav derīgs.");
        }

        // Ieradumam piešķir ID vienreiz, arī tad, ja serveris nav pieejams.
        string id = RandomNumberGenerator.GetHexString(32);

        var habit = new Habit(id, CurrentUserId, data.Name, data.Description, frequency,
            scheduledDays: data.ScheduledDays);

        // Pārveido domēna objektu koplietojamā datu modelī, ko glabā JSON failā.
        var local = new HabitData
        {
            ID = habit.ID,
            UserID = habit.UserID,
            Name = habit.Name,
            Description = habit.Description,
            isArchived = habit.isArchived,
            Frequency = habit.Frequency.ToString(),
            ScheduledDays = habit.ScheduledDays.ToArray(),
            CreatedTime = habit.CreatedTime,
            UpdatedTime = habit.UpdatedTime
        };

        // Ieradumu un izveides darbību ieraksta vienā failā.
        return store.ChangeAsync(state =>
        {
            state.Habits.Add(local);
            state.Pending.Add(new PendingHabitChange(HabitChangeKind.Create, local.ID, local));
            return (local, true);
        });
    }


    // Saglabā ieraduma labojumus ierīcē un pievieno tos nosūtīšanas rindai.
    // Koda izstrādē tika izmantots ChatGPT.
    public Task<HabitData> UpdateAsync(string id, UpdateHabitData changes)
    {
        if (!Enum.TryParse<HabitFrequency>(changes.Frequency, out var frequency) ||
            !Enum.IsDefined(frequency))
        {
            throw new ArgumentException("Ieraduma biežums nav derīgs.");
        }

        return store.ChangeAsync(state =>
        {
            HabitData data = state.Habits.Find(habit => habit.ID == id)
                ?? throw new InvalidOperationException("Ieradums nav atrasts.");

            if (data.isArchived)
            {
                throw new InvalidOperationException("Arhivētu ieradumu nevar labot.");
            }

            // Izmanto domēna pārbaudes nosaukumam un nedēļas dienām.
            var validated = new Habit(id, data.UserID, changes.Name, changes.Description,
                frequency, scheduledDays: changes.ScheduledDays);

            data.Name = validated.Name;
            data.Description = validated.Description;
            data.Frequency = validated.Frequency.ToString();
            data.ScheduledDays = validated.ScheduledDays.ToArray();
            data.UpdatedTime = DateTime.Now;

            state.Pending.Add(new PendingHabitChange(HabitChangeKind.Update, id, data));

            return (data, true);
        });
    }

    // Arhivē ieradumu ierīcē un pievieno darbību nosūtīšanas rindai.
    public Task<HabitData> ArchiveAsync(string id)
    {
        return store.ChangeAsync(state =>
        {
            HabitData data = state.Habits.Find(habit => habit.ID == id)
                ?? throw new InvalidOperationException("Ieradums nav atrasts.");

            if (data.isArchived)
            {
                return (data, false);
            }

            data.isArchived = true;
            data.UpdatedTime = DateTime.Now;
            state.Pending.Add(new PendingHabitChange(HabitChangeKind.Archive, id));

            return (data, true);
        });
    }

    // Nosūta lokāli izveidotos ieradumus un ielādē servera sarakstu.
    public async Task<bool> SyncAsync()
    {
        if (!await _syncLock.WaitAsync(0))
        {
            return false;
        }

        try
        {
            LocalHabitState snapshot = await store.ReadAsync();

            foreach (PendingHabitChange change in snapshot.Pending)
            {
                switch (change.Kind)
                {
                    case HabitChangeKind.Create when change.Data is HabitData habit:
                        await apiClient.CreateAsync(new CreateHabitData
                        {
                            ClientGeneratedId = change.HabitId,
                            Name = habit.Name,
                            Description = habit.Description,
                            Frequency = habit.Frequency,
                            ScheduledDays = habit.ScheduledDays
                        });
                        break;

                    case HabitChangeKind.Complete when change.Date is DateOnly date:
                        HabitData serverHabit = await apiClient.GetHabitAsync(change.HabitId);

                        // Atkārtoti nesūta izpildi, kas serverī jau ir saglabāta.
                        if (!serverHabit.Completions.Any(completion => completion.Date == date))
                        {
                            await apiClient.MarkCompletedAsync(change.HabitId, date);
                        }

                        break;

                    case HabitChangeKind.Update when change.Data is HabitData editedHabit:
                        await apiClient.UpdateAsync(change.HabitId, new UpdateHabitData
                        {
                            Name = editedHabit.Name,
                            Description = editedHabit.Description,
                            Frequency = editedHabit.Frequency,
                            ScheduledDays = editedHabit.ScheduledDays
                        });
                        break;

                    case HabitChangeKind.Archive:
                        await apiClient.ArchiveAsync(change.HabitId);
                        break;

                    default:
                        throw new InvalidOperationException("Neatbalstīta sinhronizācijas darbība.");
                }

                // Izņem pirmo darbību tikai pēc tam, kad serverī ir apstiprināts rezultāts.
                await store.ChangeAsync(state =>
                {
                    state.Pending.RemoveAt(0);
                    return (true, true);
                });
            }

            List<HabitData> serverHabits = await apiClient.GetHabitsAsync();

            return await store.ChangeAsync(state =>
            {
                // Saglabā lokālās izmaiņas, kuras vēl gaida nosūtīšanu.
                var pendingIds = state.Pending.Select(item => item.HabitId).ToHashSet();
                var localHabits = state.Habits.Where(habit => pendingIds.Contains(habit.ID));

                var merged = serverHabits.Where(habit => !pendingIds.Contains(habit.ID))
                    .Concat(localHabits)
                    .ToList();

                // Pārraksta failu un atjauno ekrānu tikai tad, ja saraksts ir mainījies.
                var jsonType = LocalHabitJsonContext.Default.ListHabitData;
                bool changed = JsonSerializer.Serialize(merged, jsonType)
                    != JsonSerializer.Serialize(state.Habits, jsonType);

                state.Habits = merged;
                return (changed, changed);
            });
        }
        finally
        {
            _syncLock.Release();
        }
    }
}