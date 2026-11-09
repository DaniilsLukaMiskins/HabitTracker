using HabitTrackerDomain;

//koda validacijai un kļudu labošanai bija iazmantots ChatGPT-6 Astra
//https://learn.microsoft.com/en-us saite bija izmantota metožu atrašanai
namespace HabitTrackerMaui.ViewModels;

public sealed class FrequencyOption
{
    public HabitFrequency Value { get; }
    public string Title { get; }

    public FrequencyOption(HabitFrequency value)
    {
        Value = value;
        Title = GetTitle(value);
    }

    // Attēlo biežumu un, ja pieejams, konkrētās nedēļas dienas.
    public static string GetTitle(HabitFrequency frequency,
        IEnumerable<DayOfWeek>? scheduledDays = null)
    {
        switch (frequency)
        {
            case HabitFrequency.Diena: return "Katru dienu";
            case HabitFrequency.Nedela: return "Katru nedēļu";
            case HabitFrequency.Menesis: return "Katru mēnesi";
            case HabitFrequency.Gads: return "Katru gadu";
            case HabitFrequency.DarbaDienas: return "Darba dienās";
            case HabitFrequency.Brivdienas: return "Brīvdienās";
            case HabitFrequency.NedelasDienas:
                return scheduledDays is null
                    ? "Noteiktās nedēļas dienās"
                    : string.Join(", ", scheduledDays.Select(WeekdayOption.GetTitle));
            default: return "Nezināms biežums";
        }
    }
}
