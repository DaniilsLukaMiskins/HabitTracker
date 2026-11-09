using HabitTrackerDomain;
using HabitTrackerShared;

namespace HabitTrackerMaui.ViewModels;

// Saraksta rinda tiek izveidota no jauna pēc datu izmaiņām.
public sealed class HabitListItem
{
    public string ID { get; }
    public string Name { get; }
    public string FrequencyText { get; }
    public string TodayStatus { get; }

    // Sagatavo no API saņemtos datus attēlošanai sarakstā.
    public HabitListItem(HabitData habit, DateOnly today)
    {
        ID = habit.ID;
        Name = habit.Name;
        FrequencyText = Enum.TryParse<HabitFrequency>(habit.Frequency, out var frequency)
            ? FrequencyOption.GetTitle(frequency, habit.ScheduledDays)
            : "Nezināms biežums";

        TodayStatus = habit.Completions.Any(completion => completion.Date == today)
            ? "Šodien izpildīts"
            : "Šodien vēl nav izpildīts";
    }
}