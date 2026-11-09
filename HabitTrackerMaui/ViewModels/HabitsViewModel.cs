using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HabitTrackerDomain;
using HabitTrackerMaui.Views;

using HabitTrackerMaui.Services;
using HabitTrackerShared;

//koda validacijai un kļudu labošanai bija iazmantots ChatGPT-6 Astra
//https://learn.microsoft.com/en-us saite bija izmantota metožu atrašanai
namespace HabitTrackerMaui.ViewModels;

public partial class HabitsViewModel : BaseViewModel
{
    public ObservableCollection<HabitListItem> Habits { get; } = new ObservableCollection<HabitListItem>();

    // Glabā no API saņemto sarakstu, lai filtru var mainīt bez jauna pieprasījuma.
    private List<HabitData> _allHabits = new();

    [ObservableProperty]
    private bool showArchivedOnly;

    // Pēc filtra maiņas atjauno ekrānā redzamos ieradumus.
    partial void OnShowArchivedOnlyChanged(bool value)
    {
        if (IsLoaded)
            ApplyArchiveFilter();
    }

    [ObservableProperty]
    private bool isLoaded;

    [ObservableProperty]
    private string emptyMessage = string.Empty;

    [ObservableProperty]
    private string todayText = string.Empty;

    public DateOnly LoadedDate { get; private set; }

    private readonly HabitApiClient _apiClient;

    public HabitsViewModel(IHabitRepository repository, HabitApiClient apiClient)
        : base(repository)
    {
        _apiClient = apiClient;
        EmptyMessage = "Ielādē ieradumus…";
        TodayText = string.Empty;
    }

    public override Task RefreshAsync() => LoadAsync();

    // Ielādē pašreizējā lietotāja aktīvos ieradumus.
    [RelayCommand]
    private async Task LoadAsync()
    {
        if (!BeginOperation()) return;
        IsLoaded = false;

        try
        {
            _allHabits = await _apiClient.GetHabitsAsync();
            LoadedDate = DateOnly.FromDateTime(DateTime.Today);
            TodayText = $"Šodien: {LoadedDate:dd.MM.yyyy}";

            ApplyArchiveFilter();
            IsLoaded = true;
        }
        catch (Exception exception)
        {
            _allHabits.Clear();
            Habits.Clear();
            EmptyMessage = "Dati nav pieejami. Novērsiet kļūdu un nospiediet “Atjaunot”.";
            ShowError(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Rāda aktīvos vai arhivētos ieradumus atbilstoši izvēlētajam filtram.
    private void ApplyArchiveFilter()
    {
        Habits.Clear();

        foreach (HabitData habit in _allHabits)
        {
            if (habit.isArchived == ShowArchivedOnly)
                Habits.Add(new HabitListItem(habit, LoadedDate));
        }

        EmptyMessage = ShowArchivedOnly
            ? "Arhivētu ieradumu nav."
            : "Aktīvu ieradumu nav. Pievienojiet savu pirmo ieradumu.";
    }

    // Atver jauna ieraduma formu.
    [RelayCommand]
    private async Task CreateAsync()
    {
        if (!IsLoaded || !BeginOperation()) return;
        try
        {
            // Pēc izveides jaunais ieradums būs redzams aktīvo ieradumu sarakstā.
            ShowArchivedOnly = false;
            await Shell.Current.GoToAsync(nameof(HabitEditPage));
        }
        catch (Exception exception) { ShowError(exception); }
        finally { IsBusy = false; }
    }

    // Atver izvēlētā ieraduma informāciju.
    [RelayCommand]
    private async Task OpenDetailsAsync(HabitListItem? item)
    {
        if (item == null || !IsLoaded || !BeginOperation()) return;
        try
        {
            await Shell.Current.GoToAsync(nameof(HabitDetailsPage),
                new ShellNavigationQueryParameters { { "HabitID", item.ID } });
        }
        catch (Exception exception) { ShowError(exception); }
        finally { IsBusy = false; }
    }
}

