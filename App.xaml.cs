using GuardianAngel.Core.Exceptions;
using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Interfaces.TaskList;
using GuardianAngel.Core.Interfaces.Vaccine;
using GuardianAngel.Core.Services;
using GuardianAngel.UI.Services;

namespace GuardianAngel
{
    public partial class App : Application
    {
        private readonly ITaskListService _taskListService;
        private readonly IBabyProfileService _babyProfileService;
        private readonly IVaccineService _vaccineService;
        private readonly IVaccineCatalog _vaccineCatalog;
        private Task? _startupTask;

        public App(ITaskListService taskListService, IBabyProfileService babyProfileService, IVaccineService vaccineService,
            IVaccineCatalog vaccineCatalog)
        {
            InitializeComponent();

            //Both palettes (boy and girl) are light. Following a dark system theme gave native controls dark-theme colors
            //on our light surfaces, e.g. a near-white back arrow on the light nav bar, so the theme stays pinned.
            UserAppTheme = AppTheme.Light;

            PaletteService.ApplySaved();

            _taskListService = taskListService;
            _babyProfileService = babyProfileService;
            _vaccineService = vaccineService;
            _vaccineCatalog = vaccineCatalog;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            //Matches the Shell nav bar so the window's top edge follows the current palette, including after a switch
            //(Windows and Mac Catalyst only)
            TitleBar titleBar = new() { Title = "GuardianAngel" };
            titleBar.SetDynamicResource(TitleBar.BackgroundColorProperty, "GuardianAngelBackground");
            titleBar.SetDynamicResource(TitleBar.ForegroundColorProperty, "GuardianAngelText");
            //The title bar icon: the Windows icon art, 16x16 (Windows only: titlebar_icon.svg is generated into a png)
            titleBar.Icon = "titlebar_icon.png";

            Window window = new(new AppShell()) { TitleBar = titleBar };
            window.Created += OnWindowCreated;
            window.ModalPushed += OnModalPushed;
            return window;
        }

        //Android: a modal opens in its own dialog window, which the status bar call at startup doesn't reach. The dispatch
        //lets the dialog finish showing first. Other platforms do nothing.
        private static void OnModalPushed(object? sender, ModalPushedEventArgs e)
        {
            if (e.Modal is Page modal)
            {
                modal.Dispatcher.Dispatch(PaletteService.ApplyModalStatusBar);
            }
        }

        //Pages already exist at this point and fill in through CollectionChanged as the caches load.
        //Created can fire again if the platform re-creates the native window, possibly while an earlier run is still
        //awaiting. Every invocation shares one startup run, so the seeder's check-then-insert can never run twice,
        //and a failed load shows its alerts only once.
        private async void OnWindowCreated(object? sender, EventArgs e)
        {
            PaletteService.ApplyStatusBar(); //Android: the saved palette was applied before any window existed

            if (sender is not Window { Page: { } page })
            {
                return; //Only subscribed on windows built in CreateWindow, which always carry the shell
            }

            if (_startupTask is null || _startupTask.IsFaulted || _startupTask.IsCanceled)
            {
                _startupTask = RunStartupAsync(page);
            }

            await _startupTask;
        }

        private async Task RunStartupAsync(Page page)
        {
            while (true)
            {
                try
                {
                    //Profiles first, so any baby a task or vaccination record refers to already exists. On a retry, whichever load already
                    //succeeded returns its finished result instead of loading again, so nothing is duplicated.
                    await _babyProfileService.InitializeAsync();
                    await _taskListService.InitializeAsync();
                    await _vaccineService.InitializeAsync();
                    break;
                }
                catch (DbCommunicationException)
                {
                    if (await AlertService.ShowStartupLoadFailedAsync(page))
                    {
                        continue; //"Try again"
                    }

                    //"Continue anyway": seeding is skipped, since an empty cache here doesn't mean an empty database
                    await AlertService.ShowRunningWithoutDataAsync(page);
                    return;
                }
            }

            //Seeds through the cache, so TaskListService stays the only task writer (ADR-001). Deliberately not caught:
            //seeding only runs in Debug builds, so a failed seed should crash loudly rather than be reported to a user.
            await TrackerDataSeeder.SeedIfEmptyAsync(_taskListService);
#if THROWAWAY_DATA
            //Only the throwaway-data build (#236): a normal Debug build opens real data, so it never gets sample babies (ADR-009)
            await TrackerDataSeeder.SeedSampleBabiesIfEmptyAsync(_babyProfileService, _vaccineService, _vaccineCatalog);
#endif
        }
    }
}
