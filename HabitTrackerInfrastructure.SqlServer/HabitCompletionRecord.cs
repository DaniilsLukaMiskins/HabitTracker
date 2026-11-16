using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HabitTrackerInfrastructure.SqlServer;
// Koda izstrādē tika izmantots ChatGPT.
// Vienam ieradumam vienā datumā drīkst būt tikai viena atzīme.
[Index(nameof(HabitID), nameof(Date), IsUnique = true)]
internal sealed class HabitCompletionRecord
{
    [Key, MaxLength(128)]
    public required string ID { get; set; }

    [MaxLength(128), ForeignKey(nameof(Habit))]
    public required string HabitID { get; set; }

    [Column(TypeName = "date")]
    public DateOnly Date { get; set; }

    public HabitRecord Habit { get; set; } = null!;
}