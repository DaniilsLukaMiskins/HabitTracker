using System.Text.Json;
using System.Text.Json.Serialization;
using HabitTrackerShared;

namespace HabitTrackerMaui.Services;

// Saglabā ieradumus un neapstiprinātās izmaiņas ierīcē.
// Koda izstrādē tika izmantots ChatGPT.
public sealed class LocalHabitStore(string path)
{
    private readonly string _path = Path.GetFullPath(path);
    private readonly SemaphoreSlim _lock = new(1, 1);

    internal async Task<LocalHabitState> ReadAsync()
    {
        await _lock.WaitAsync();
        try
        {
            return await LoadAsync();
        }
        finally
        {
            _lock.Release();
        }
    }

    internal async Task<T> ChangeAsync<T>(
        Func<LocalHabitState, (T Result, bool Changed)> change)
    {
        await _lock.WaitAsync();
        try
        {
            LocalHabitState state = await LoadAsync();
            var (result, changed) = change(state);

            if (changed)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                string temporaryPath = _path + ".tmp";

                // Vispirms pabeidz ierakstīšanu pagaidu failā.
                await using (var stream = File.Create(temporaryPath))
                {
                    await JsonSerializer.SerializeAsync(
                        stream, state, LocalHabitJsonContext.Default.LocalHabitState);
                }

                // Aizstāj iepriekšējo failu tikai pēc veiksmīgas ierakstīšanas.
                File.Move(temporaryPath, _path, overwrite: true);
            }

            return result;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<LocalHabitState> LoadAsync()
    {
        try
        {
            await using var stream = File.OpenRead(_path);
            return await JsonSerializer.DeserializeAsync(
                stream, LocalHabitJsonContext.Default.LocalHabitState)
                ?? throw new InvalidOperationException("Ieradumu fails ir tukšs.");
        }
        catch (IOException exception)
            when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            // Pirmajā palaišanas reizē saglabātā faila vēl nav.
            return new LocalHabitState();
        }
    }
}

internal sealed class LocalHabitState
{
    // Ieradumi, kurus lietotne var parādīt bez savienojuma ar serveri.
    public List<HabitData> Habits { get; set; } = new();

    // Darbības, kuras vēl jānosūta uz serveri vai jāapstiprina.
    public List<PendingHabitChange> Pending { get; set; } = new();

    // Pēdējās servera noraidītās darbības skaidrojums.
    public string? RejectedChange { get; set; }
}

internal enum HabitChangeKind
{
    Create,
    Update,
    Complete,
    Archive
}

// Data izmanto izveidei un labošanai, Date — izpildes atzīmēšanai.
internal sealed record PendingHabitChange(
    HabitChangeKind Kind,
    string HabitId,
    HabitData? Data = null,
    DateOnly? Date = null);

[JsonSerializable(typeof(LocalHabitState))]
internal partial class LocalHabitJsonContext : JsonSerializerContext
{
}