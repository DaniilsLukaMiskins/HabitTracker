using System;
using System.Collections.Generic;
using System.Text;

namespace HabitTrackerShared
{
    public class CreateHabitData // Dati jauna ieraduma izveidei
    {
        // MAUI izveido šo ID bezsaistē un nosūta to serverim sinhronizācijas laikā.

        public string? ClientGeneratedId { get; set; }
        public string UserID { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string Frequency { get; set; } = "Diena";

        // Izvēlētās nedēļas dienas ieraduma izpildei.
        public DayOfWeek[]? ScheduledDays { get; set; }
    }
}
