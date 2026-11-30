using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HabitTrackerDomain;
using HabitTrackerMaui.Services;
using HabitTrackerShared;

namespace HabitTrackerMaui.ViewModels;

// Koda izstrādē tika izmantots ChatGPT.
public partial class HabitEditViewModel : BaseViewModel, IQueryAttributable
{
    

    private readonly HabitSyncService _syncService;
    private string? _habitID;
    private bool _formLoaded;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string? description;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWeekdays))]
    private FrequencyOption? selectedFrequency;

    [ObservableProperty]
    private bool canSave;

    public List<FrequencyOption> Frequencies { get; } = new();

    // Dienas formā attēlo no pirmdienas līdz svētdienai.
    public List<WeekdayOption> Weekdays { get; } = new()
    {
        new(DayOfWeek.Monday),
        new(DayOfWeek.Tuesday),
        new(DayOfWeek.Wednesday),
        new(DayOfWeek.Thursday),
        new(DayOfWeek.Friday),
        new(DayOfWeek.Saturday),
        new(DayOfWeek.Sunday)
    };

    public bool ShowWeekdays => SelectedFrequency?.Value == HabitFrequency.NedelasDienas;

    public HabitEditViewModel(IHabitRepository repository, HabitSyncService syncService)
    : base(repository)
    {
        _syncService = syncService;
        Title = "Jauns ieradums";

        // Sagatavo atkārtošanās biežuma izvēles.
        foreach (HabitFrequency frequency in Enum.GetValues<HabitFrequency>())
            Frequencies.Add(new FrequencyOption(frequency));

        SelectedFrequency = Frequencies[0];
    }

    // Saņem rediģējamā ieraduma ID no detaļu ekrāna.
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("HabitID", out object? value) && value is string id)
        {
            _habitID = id;
            Title = "Rediģēt ieradumu";
        }
    }

    public override Task RefreshAsync() => LoadAsync();

    // Rediģējot ielādē esošās vērtības no servera.
    [RelayCommand]
    private async Task LoadAsync()
    {
        // Atgriežoties lietotnē, saglabā vēl neiesniegtās formas vērtības.
        if (_formLoaded || !BeginOperation()) return;

        try
        {
            if (_habitID != null)
            {
                HabitData habit = await _syncService.GetHabitAsync(_habitID);

                if (habit.isArchived)
                    throw new InvalidOperationException("Arhivētu ieradumu nevar rediģēt.");

                var frequency = Frequencies.Find(option =>
                    option.Value.ToString() == habit.Frequency);

                if (frequency is null)
                    throw new InvalidOperationException("Serveris atgrieza nederīgu ieraduma biežumu.");

                Name = habit.Name;
                Description = habit.Description;
                SelectedFrequency = frequency;
                // Atjauno saglabāto dienu izvēli rediģēšanas formā.
                foreach (WeekdayOption weekday in Weekdays)
                {
                    weekday.IsSelected = habit.ScheduledDays?.Contains(weekday.Day) == true;
                }
            }

            _formLoaded = true;
            CanSave = true;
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

    // Nosūta formas datus uz serveri un pēc saglabāšanas atgriežas iepriekšējā ekrānā.
    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!CanSave || !BeginOperation()) return;

        try
        {
            if (SelectedFrequency is not FrequencyOption frequency)
                throw new ArgumentException("Izvēlieties atkārtošanās biežumu.");

            // Nosūta izvēlētās dienas tikai nedēļas dienu režīmā.
            DayOfWeek[]? scheduledDays = null;

            if (frequency.Value == HabitFrequency.NedelasDienas)
            {
                scheduledDays = Weekdays
                    .Where(weekday => weekday.IsSelected)
                    .Select(weekday => weekday.Day)
                    .ToArray();

                if (scheduledDays.Length == 0)
                    throw new ArgumentException("Izvēlieties vismaz vienu nedēļas dienu.");
            }

            HabitData savedHabit;

            if (_habitID is null)
            {
                // Jaunu ieradumu un nosūtāmo darbību saglabā ierīcē.
                savedHabit = await _syncService.CreateAsync(new CreateHabitData
                {
                    Name = Name,
                    Description = Description,
                    Frequency = frequency.Value.ToString(),
                    ScheduledDays = scheduledDays
                });
            }
            else
            {
                savedHabit = await _syncService.UpdateAsync(_habitID, new UpdateHabitData
                {
                    Name = Name,
                    Description = Description,
                    Frequency = frequency.Value.ToString(),
                    ScheduledDays = scheduledDays
                });
            }

            // Ja navigācija neizdodas, atkārtota saglabāšana labos jau izveidoto ieradumu.
            _habitID = savedHabit.ID;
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

    // Atgriežas iepriekšējā ekrānā bez saglabāšanas.
    [RelayCommand]
    private async Task CancelAsync()
    {
        if (!BeginOperation()) return;

        try
        {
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