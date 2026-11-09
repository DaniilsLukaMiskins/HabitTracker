using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HabitTrackerDomain;
using HabitTrackerMaui.Services;
using HabitTrackerMaui.Views;
using HabitTrackerShared;

namespace HabitTrackerMaui.ViewModels;

// Koda izstrādē tika izmantots ChatGPT.
public partial class HabitDetailsViewModel : BaseViewModel, IQueryAttributable
{
    private readonly HabitApiClient _apiClient;
    private string _habitID = string.Empty;

    [ObservableProperty]
    private Habit? habit;

    [ObservableProperty]
    private bool canChange;

    [ObservableProperty]
    private string frequencyText = string.Empty;

    [ObservableProperty]
    private string statusText = string.Empty;

    [ObservableProperty]
    private DateTime? selectedDate;

    [ObservableProperty]
    private string selectedDateStatus = string.Empty;

    [ObservableProperty]
    private string successMessage = string.Empty;

    public ObservableCollection<string> History { get; } = new();

    public HabitDetailsViewModel(IHabitRepository repository, HabitApiClient apiClient)
        : base(repository)
    {
        _apiClient = apiClient;
        SelectedDate = DateTime.Today;
    }

    // Saņem atvērtā ieraduma ID no saraksta ekrāna.
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("HabitID", out object? value) && value is string id)
        {
            _habitID = id;
            SelectedDate = DateTime.Today;
        }
    }

    public override Task RefreshAsync() => LoadAsync();

    // Ielādē izvēlēto ieradumu un tā izpildes vēsturi no API.
    [RelayCommand]
    private async Task LoadAsync()
    {
        if (!BeginOperation()) return;
        CanChange = false;

        try
        {
            HabitData data = await _apiClient.GetHabitAsync(_habitID);
            DisplayApiHabit(data);
        }
        catch (Exception exception)
        {
            Habit = null;
            History.Clear();
            ShowError(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Pārveido API atbildi par objektu, ko izmanto detaļu ekrāns.
    private void DisplayApiHabit(HabitData data)
    {
        if (!Enum.TryParse<HabitFrequency>(data.Frequency, out var frequency))
            throw new InvalidOperationException("Serveris atgrieza nederīgu ieraduma biežumu.");

        var completions = data.Completions.Select(completion =>
            new HabitCompletion(completion.ID, completion.HabitID, completion.Date));

        Habit habit = HabitTrackerDomain.Habit.Restore(
            data.ID,
            data.UserID,
            data.Name,
            data.Description,
            frequency,
            data.CreatedTime,
            data.UpdatedTime,
            data.isArchived,
            completions,
            data.ScheduledDays);

        DisplayHabit(habit);
    }

    // Sagatavo ieraduma datus attēlošanai.
    private void DisplayHabit(Habit habit)
    {
        Habit = habit;
        CanChange = !habit.isArchived;
        FrequencyText = FrequencyOption.GetTitle(habit.Frequency, habit.ScheduledDays);
        StatusText = habit.isArchived ? "Arhivēts" : "Aktīvs";

        List<DateOnly> dates = new();
        foreach (HabitCompletion completion in habit.Completions)
            dates.Add(completion.Date);

        // Jaunākie izpildes datumi ir saraksta sākumā.
        dates.Sort();
        dates.Reverse();

        History.Clear();
        foreach (DateOnly date in dates)
            History.Add(date.ToString("dd.MM.yyyy"));

        if (dates.Count == 0)
            History.Add("Izpildes ierakstu vēl nav.");

        UpdateSelectedDateStatus();
    }

    partial void OnSelectedDateChanged(DateTime? value) => UpdateSelectedDateStatus();

    // Pārbauda izpildi izvēlētajā datumā.
    private void UpdateSelectedDateStatus()
    {
        if (SelectedDate == null)
            SelectedDateStatus = "Izvēlieties izpildes datumu.";
        else if (Habit?.IsCompletedOn(DateOnly.FromDateTime(SelectedDate.Value)) == true)
            SelectedDateStatus = "Šajā datumā jau izpildīts.";
        else
            SelectedDateStatus = "Šajā datumā vēl nav izpildīts.";
    }

    // Saglabā izpildi serverī un atjauno ekrānu no API atbildes.
    [RelayCommand]
    private async Task MarkCompletedAsync()
    {
        if (!CanChange || !BeginOperation()) return;
        SuccessMessage = string.Empty;

        try
        {
            if (SelectedDate is not DateTime selectedDate)
                throw new ArgumentException("Izvēlieties izpildes datumu.");

            HabitData data = await _apiClient.MarkCompletedAsync(
                _habitID, DateOnly.FromDateTime(selectedDate));

            DisplayApiHabit(data);
            SuccessMessage = "Izpilde saglabāta.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Atver ieraduma rediģēšanas formu.
    [RelayCommand]
    private async Task EditAsync()
    {
        if (!CanChange || !BeginOperation()) return;

        try
        {
            await Shell.Current.GoToAsync(nameof(HabitEditPage),
                new ShellNavigationQueryParameters { { "HabitID", _habitID } });
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Pēc apstiprinājuma arhivē ieradumu.
    [RelayCommand]
    private async Task ArchiveAsync()
    {
        if (!CanChange || !BeginOperation()) return;
        SuccessMessage = string.Empty;

        try
        {
            bool confirmed = await Shell.Current.DisplayAlertAsync(
                "Arhivēt ieradumu?",
                "Ieradums pazudīs no aktīvo ieradumu saraksta. Izpildes vēsture tiks saglabāta.",
                "Arhivēt",
                "Atcelt");

            if (!confirmed) return;

            // Arhivē ieradumu caur API un attēlo servera atbildi.
            HabitData data = await _apiClient.ArchiveAsync(_habitID);
            DisplayApiHabit(data);
            SuccessMessage = "Ieradums arhivēts.";

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}