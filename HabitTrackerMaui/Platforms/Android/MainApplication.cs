using Android.App;
using Android.Runtime;

namespace HabitTrackerMaui
{
#if DEBUG
    // Atļauj HTTP savienojumu ar lokālo API atkļūdošanas laikā.
    [Application(UsesCleartextTraffic = true)]
#else
    [Application]
#endif
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
