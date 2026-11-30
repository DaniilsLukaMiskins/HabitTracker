using Microsoft.Extensions.DependencyInjection;
using HabitTrackerMaui.ViewModels;
using HabitTrackerMaui.Services;

//koda validacijai un kļudu labošanai bija iazmantots ChatGPT-6 Astra
//https://learn.microsoft.com/en-us saite bija izmantota metožu atrašanai
namespace HabitTrackerMaui
{
    public partial class App : Application
    {
        private readonly IServiceProvider _services;

        public App(IServiceProvider services)
        {
            InitializeComponent();
            _services = services;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // Galveno logu izveido ar reģistrēto navigāciju.
            Window window = new Window(_services.GetRequiredService<AppShell>());
            window.Resumed += OnWindowResumed;
            StartAutomaticSync(window);
            return window;
        }


        // Sinhronizē datus, kamēr lietotnes logs ir aktīvs.
        // Koda izstrādē tika izmantots ChatGPT.
        private void StartAutomaticSync(Window window)
        {
            var syncService = _services.GetRequiredService<HabitSyncService>();
            var timer = window.Dispatcher.CreateTimer();
            timer.Interval = TimeSpan.FromSeconds(15);

            bool syncing = false;
            bool refreshPending = false;

            async Task SynchronizeAsync()
            {
                if (syncing)
                {
                    return;
                }

                syncing = true;
                try
                {
                    if (await syncService.SyncAsync())
                    {
                        refreshPending = true;
                    }

                    // Rediģēšanas laikā nepārlādē formu ar nesaglabātām izmaiņām.
                    if (timer.IsRunning && refreshPending &&
                        Shell.Current?.CurrentPage?.BindingContext is BaseViewModel viewModel &&
                        viewModel is not HabitEditViewModel && !viewModel.IsBusy)
                    {
                        await viewModel.RefreshAsync();
                        refreshPending = false;
                    }
                }
                catch (Exception exception)
                {
                    // Ja API nav pieejams, taimeris mēģinās vēlreiz.
                    System.Diagnostics.Debug.WriteLine(exception);
                }
                finally
                {
                    syncing = false;
                }
            }

            timer.Tick += async (_, _) => await SynchronizeAsync();

            window.Activated += async (_, _) =>
            {
                if (!timer.IsRunning)
                {
                    timer.Start();
                }

                await SynchronizeAsync();
            };

            window.Stopped += (_, _) => timer.Stop();
            window.Destroying += (_, _) => timer.Stop();
        }

        // Atjauno atvērtās lapas datus pēc atgriešanās lietotnē.
        private async void OnWindowResumed(object? sender, EventArgs e)
        {
            if (Shell.Current?.CurrentPage?.BindingContext is BaseViewModel viewModel)
            {
                await viewModel.RefreshAsync();
            }
        }
    }
}