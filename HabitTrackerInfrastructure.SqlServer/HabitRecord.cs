using HabitTrackerDomain;
using System.ComponentModel.DataAnnotations;

namespace HabitTrackerInfrastructure.SqlServer;

//kodu izstradašanai bija izmantots ChatGPT
// Datubāzē saglabājamie ieraduma dati.
internal sealed class HabitRecord
{
    [Key, MaxLength(128)]
    public required string ID { get; set; }

    // Lietotāja identifikators, kuram pieder ieradums.
    public required string UserID { get; set; }

    public required string Name { get; set; }
    public string? Description { get; set; }

    public HabitFrequency Frequency { get; set; }

    // Nedēļas dienas, kurās paredzēts veikt ieradumu.
    public List<DayOfWeek> ScheduledDays { get; set; } = new();

    public bool IsArchived { get; set; }
    public DateTime CreatedTime { get; set; }
    public DateTime UpdatedTime { get; set; }

    // Vienam ieradumam var būt vairākas izpildes atzīmes.
    public List<HabitCompletionRecord> Completions { get; set; } = new();
}