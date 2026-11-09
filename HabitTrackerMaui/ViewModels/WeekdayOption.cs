using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace HabitTrackerMaui.ViewModels;

// Koda izstrādē tika izmantots ChatGPT.
// Apzīmē vienu nedēļas dienu un tās izvēles stāvokli.
public sealed class WeekdayOption : ObservableObject
{
    private bool _isSelected;

    public WeekdayOption(DayOfWeek day)
    {
        Day = day;
        Title = GetTitle(day);
    }

    public DayOfWeek Day { get; }
    public string Title { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public static string GetTitle(DayOfWeek day)
    {
        return CultureInfo.GetCultureInfo("lv-LV").DateTimeFormat.GetDayName(day);
    }
}