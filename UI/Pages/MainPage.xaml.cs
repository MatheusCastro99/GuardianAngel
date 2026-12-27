using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Interfaces.Cub;
using GuardianAngel.Core.Interfaces.TaskList;
using GuardianAngel.Core.Interfaces.Vaccine;
using GuardianAngel.Core.Interfaces;
using GuardianAngel.Core.Models.Baby;
using GuardianAngel.Core.Models.Vaccine;
using GuardianAngel.Core.Services.Cub;
using GuardianAngel.UI.Services;
using System.Collections.ObjectModel;
using System.Globalization;

namespace GuardianAngel.UI.Pages
{
    public partial class MainPage : ContentPage
    {
        private readonly ITaskListService _taskListService;
        private readonly IBabyProfileService _babyProfileService;
        private readonly IVaccineCatalog _vaccineCatalog;
        private readonly IVaccineService _vaccineService;
        private readonly IApiKeyStore _apiKeyStore;
        private readonly CubReplyService _cubReplyService;
        private readonly ICubPersonalityStore _personalityStore;
        private readonly IBabyFilterService _babyFilterService;
        private bool _isNavigating;
        private bool _returnFocusToAddProfile;
        private Window? _resumedWindow;
        private DateTime _cardsDrawnOn = DateTime.Today;

        public string GreetingText => DateTime.Now.Hour switch
        {
            >= 5 and < 12 => "Good morning",
            >= 12 and < 18 => "Good afternoon",
            _ => "Good evening"
        };

        public ObservableCollection<BabyModel> BabyProfiles { get; }
        public bool HasBabyProfiles => BabyProfiles.Count > 0;
        public bool HasNoBabyProfiles => !HasBabyProfiles;
        public string ProfileCountText => BabyProfiles.Count switch
        {
            0 => "None yet",
            1 => "1 baby",
            _ => $"{BabyProfiles.Count} babies"
        };

        //Each baby's vaccine tag, only for babies with something due; the cards look theirs up through VaccineTagConverter
        public IReadOnlyDictionary<Guid, string> VaccineTagsByBabyId { get; private set; } = new Dictionary<Guid, string>();

        public string WeeklyAppointmentText => CountAppointmentsThisWeek() switch
        {
            0 => "Nothing planned",
            1 => "1 planned",
            var count => $"{count} planned"
        };

        public string CompletedTaskText => _taskListService.Tasks.Count(task => task.IsCompleted) switch
        {
            0 => "None yet",
            1 => "1 done",
            var count => $"{count} done"
        };

        public MainPage(ITaskListService taskListService, IBabyProfileService babyProfileService, IVaccineCatalog vaccineCatalog, IVaccineService vaccineService, IApiKeyStore apiKeyStore,
            CubReplyService cubReplyService, ICubPersonalityStore personalityStore, IBabyFilterService babyFilterService)
        {
            InitializeComponent();

            _taskListService = taskListService;
            _babyProfileService = babyProfileService;
            _vaccineCatalog = vaccineCatalog;
            _vaccineService = vaccineService;
            _apiKeyStore = apiKeyStore;
            _cubReplyService = cubReplyService;
            _personalityStore = personalityStore;
            _babyFilterService = babyFilterService;
            BabyProfiles = babyProfileService.BabyProfiles;

            _taskListService.Tasks.CollectionChanged += (_, _) => RefreshDashboardState();
            BabyProfiles.CollectionChanged += (_, _) => RefreshDashboardState();
            _vaccineService.VaccinationRecords.CollectionChanged += (_, _) => RefreshDashboardState(); //Saving a record replaces it, so edits land here too

            BindingContext = this;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            //TaskListService.SetCompletionAsync updates the cached task in place without raising CollectionChanged,
            //so returning to this tab is what brings the completion count back in sync.
            RefreshDashboardState();
            RefreshBabyCards();
            HookWindowResumed();

            ReturnFocusToAddProfile();

            _ = Companion.GreetAsync();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            Companion.StopGreeting();
        }

        //The tab stays alive while the app is in the background, so a new day or a new time of day while away
        //is only noticed when the app comes back. The page hooks its own window, once, as soon as it has one.
        private void HookWindowResumed()
        {
            if (Window is null || ReferenceEquals(Window, _resumedWindow))
            {
                return;
            }

            if (_resumedWindow is not null)
            {
                _resumedWindow.Resumed -= OnWindowResumed;
            }

            _resumedWindow = Window;
            _resumedWindow.Resumed += OnWindowResumed;
        }

        private void OnWindowResumed(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(() =>
        {
            RefreshDashboardState();
            RefreshBabyCards();
        });

        //Dispatched, so the switch isn't made inside the size change that asked for it (see ChatPage.OnCubCardSizeChanged)
        private void OnGreetingSizeChanged(object? sender, EventArgs e) => Dispatcher.Dispatch(LayOutGreeting);

        //The greeting shares its row with the palette switch. When one of its words wouldn't fit beside the switch (large text), it takes
        //its own full-width row under the switch instead of breaking mid-word. Where there is no switch (Windows) it stays on the first row.
        //The choice comes from the grid's width and the natural widths, never from the current layout, so it can't flip back and forth
        private void LayOutGreeting()
        {
            if (GreetingGrid.Width <= 0)
            {
                return;
            }

            double switchWidth = GreetingPaletteSwitch.IsVisible
                ? GreetingPaletteSwitch.Measure(double.PositiveInfinity, double.PositiveInfinity).Width
                : 0;
            bool greetingBelow = switchWidth > 0 && WordFit.WidestWord(GreetingLabel, GreetingCell) > GreetingGrid.Width - switchWidth;

            GreetingGrid.RowDefinitions = Rows(greetingBelow ? 3 : 2);
            Grid.SetRow(GreetingCell, greetingBelow ? 1 : 0);
            Grid.SetColumnSpan(GreetingCell, greetingBelow ? 2 : 1);
            Grid.SetRow(CalmLabel, greetingBelow ? 2 : 1);
        }

        private void OnSummaryTilesSizeChanged(object? sender, EventArgs e) => LayOutSummaryTiles();

        //Week, Tasks and Babies sit three across while every title fits its column. When one wouldn't (a narrow phone, or larger text)
        //the tiles become three full-width rows, emoji left and title with value right, instead of breaking a title mid-word. The choice
        //comes from the grid's width and the titles' natural width, never from the current layout, so it can't flip back and forth
        private void LayOutSummaryTiles()
        {
            if (SummaryTiles.Width <= 0)
            {
                return;
            }

            (Border Tile, Grid Body, Border Icon, Label Title, Label Value)[] tiles =
            [
                (WeekTile, WeekTileBody, WeekIcon, WeekTitle, WeekValue),
                (TasksTile, TasksTileBody, TasksIcon, TasksTitle, TasksValue),
                (BabiesTile, BabiesTileBody, BabiesIcon, BabiesTitle, BabiesValue)
            ];

            double columnWidth = (SummaryTiles.Width - 2 * SummaryTiles.ColumnSpacing) / 3;
            double widestTitle = tiles.Max(tile => tile.Title.Measure(double.PositiveInfinity, double.PositiveInfinity).Width);
            bool acrossFits = widestTitle <= columnWidth - tiles[0].Tile.Padding.HorizontalThickness;

            SummaryTiles.ColumnDefinitions = acrossFits ? Columns(3) : Columns(1);
            SummaryTiles.RowDefinitions = Rows(acrossFits ? 0 : 3);
            SummaryTiles.RowSpacing = acrossFits ? 0 : SummaryTiles.ColumnSpacing;

            for (int i = 0; i < tiles.Length; i++)
            {
                var (tile, body, icon, title, value) = tiles[i];

                Grid.SetColumn(tile, acrossFits ? i : 0);
                Grid.SetRow(tile, acrossFits ? 0 : i);

                body.ColumnSpacing = acrossFits ? 0 : 14;
                body.RowSpacing = acrossFits ? 8 : 2;
                body.RowDefinitions = Rows(acrossFits ? 3 : 2);

                //Across: emoji over title over value, centered. Rows: the emoji spans both lines on the left
                Grid.SetColumn(icon, 0);
                Grid.SetRow(icon, 0);
                Grid.SetColumnSpan(icon, acrossFits ? 2 : 1);
                Grid.SetRowSpan(icon, acrossFits ? 1 : 2);
                icon.VerticalOptions = LayoutOptions.Center;

                Grid.SetColumn(title, acrossFits ? 0 : 1);
                Grid.SetRow(title, acrossFits ? 1 : 0);
                Grid.SetColumnSpan(title, acrossFits ? 2 : 1);

                Grid.SetColumn(value, acrossFits ? 0 : 1);
                Grid.SetRow(value, acrossFits ? 2 : 1);
                Grid.SetColumnSpan(value, acrossFits ? 2 : 1);

                TextAlignment alignment = acrossFits ? TextAlignment.Center : TextAlignment.Start;
                title.HorizontalTextAlignment = alignment;
                value.HorizontalTextAlignment = alignment;
            }
        }

        //Dispatched, so the switch isn't made inside the size change that asked for it (see ChatPage.OnCubCardSizeChanged)
        private void OnProfilesHeaderSizeChanged(object? sender, EventArgs e) => Dispatcher.Dispatch(LayOutProfilesHeader);

        //"Baby profiles" and its line sit beside Add profile while the title fits on one line and no word of the subtitle breaks. When the
        //column they get is narrower (large text), the button drops under the subtitle, so the text keeps the full width. The choice comes
        //from the header's width and the natural widths, never from the current layout, so it can't flip back and forth
        private void LayOutProfilesHeader()
        {
            if (ProfilesHeader.Width <= 0)
            {
                return;
            }

            double buttonWidth = AddProfileButton.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
            double textColumn = ProfilesHeader.Width - buttonWidth - ProfilesHeader.ColumnSpacing;
            double titleWidth = ProfilesTitle.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
            double subtitleWord = WordFit.WidestWord(ProfilesSubtitle, ProfilesHeader);
            bool buttonBelow = Math.Max(titleWidth, subtitleWord) > textColumn;

            ProfilesHeader.ColumnSpacing = buttonBelow ? 0 : 12;
            ProfilesHeader.RowSpacing = buttonBelow ? 12 : 0;

            Grid.SetColumnSpan(ProfilesHeaderText, buttonBelow ? 2 : 1);

            Grid.SetColumn(AddProfileButton, buttonBelow ? 0 : 1);
            Grid.SetColumnSpan(AddProfileButton, buttonBelow ? 2 : 1);
            Grid.SetRow(AddProfileButton, buttonBelow ? 1 : 0);
            AddProfileButton.HorizontalOptions = buttonBelow ? LayoutOptions.Start : LayoutOptions.Fill;
        }

        private static ColumnDefinitionCollection Columns(int count)
        {
            var columns = new ColumnDefinitionCollection();

            for (int i = 0; i < count; i++)
            {
                columns.Add(new ColumnDefinition(GridLength.Star));
            }

            return columns;
        }

        private static RowDefinitionCollection Rows(int count)
        {
            var rows = new RowDefinitionCollection();

            for (int i = 0; i < count; i++)
            {
                rows.Add(new RowDefinition(GridLength.Auto));
            }

            return rows;
        }

        private int CountAppointmentsThisWeek()
        {
            DayOfWeek firstDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            DateTime today = DateTime.Today;

            DateTime weekStart = today.AddDays(-(((int)today.DayOfWeek - (int)firstDayOfWeek + 7) % 7));
            DateTime weekEnd = weekStart.AddDays(6);

            return _taskListService.GetAppointments()
                .Count(appointment => appointment.AppointmentDate.HasValue
                    && appointment.AppointmentDate.Value.Date >= weekStart
                    && appointment.AppointmentDate.Value.Date <= weekEnd);
        }

        private async void OnAddBabyProfileClicked(object? sender, EventArgs e)
        {
            await ModalGuard.PushOnceAsync(Navigation, () =>
            {
                _returnFocusToAddProfile = true; //Only when the form really opens: the OnAppearing after its close uses it up
                return new AddBabyPage(_babyProfileService);
            });
        }

        //Closing Add baby after key input (hardware or injected) can leave Android's focus on Shell's page container, which draws
        //its default focus highlight, a grey, over the whole page. A tapped Save puts Android back in touch mode, but the grey drawn
        //at the close stays. Out of touch mode, focus goes back to the control that opened the modal. In touch mode the stale focus
        //is cleared, which removes the grey and leaves nothing focused, as after any tap. Opening Add baby from here sets the flag;
        //the OnAppearing that follows its close uses it up.
        private void ReturnFocusToAddProfile()
        {
            if (!_returnFocusToAddProfile)
            {
                return;
            }

            _returnFocusToAddProfile = false;

#if ANDROID
            Dispatcher.Dispatch(() =>
            {
                if (AddProfileButton.Handler?.PlatformView is not Android.Views.View nativeButton)
                {
                    return;
                }

                if (nativeButton.IsInTouchMode)
                {
                    nativeButton.RootView?.FindFocus()?.ClearFocus();
                }
                else
                {
                    nativeButton.RequestFocus();
                }
            });
#endif
        }

        //Editing and deleting live on the profile page (ADR-004); the card only opens it
        private async void OnBabyProfileTapped(object? sender, TappedEventArgs e) => await OpenProfileAsync(sender);

        private async void OnViewProfileClicked(object? sender, EventArgs e) => await OpenProfileAsync(sender);

        private async Task OpenProfileAsync(object? sender)
        {
            if (sender is not BindableObject { BindingContext: BabyModel babyProfile })
            {
                return;
            }

            await PushOnceAsync(() => new BabyProfilePage(_babyProfileService, _vaccineCatalog, _vaccineService, babyProfile.Id));
        }

        //The chat is a pushed page like the profile (ADR-016). It starts empty every time: the conversation isn't kept
        private async void OnTalkToCubRequested(object? sender, EventArgs e) => await PushOnceAsync(() =>
            new ChatPage(_apiKeyStore, _cubReplyService, _personalityStore, _babyProfileService, _babyFilterService, _vaccineService, _vaccineCatalog));

        //A double-click, or a click on the button that also reaches the card, can ask twice. The flag covers the
        //push while it's in flight; the stack check covers a late second request after it landed.
        private async Task PushOnceAsync(Func<Page> createPage)
        {
            if (_isNavigating || Navigation.NavigationStack.Count > 1)
            {
                return;
            }

            _isNavigating = true;

            try
            {
                await Navigation.PushAsync(createPage());
            }
            finally
            {
                _isNavigating = false;
            }
        }

        //Wording approved in #81. Due today wins over due soon, and overdue isn't shown here: it stays on the profile as a gentle reminder.
        private Dictionary<Guid, string> BuildVaccineTags()
        {
            Dictionary<Guid, string> vaccineTagsByBabyId = [];

            foreach (IGrouping<Guid, VaccinationRecordModel> babyRecords in _vaccineService.VaccinationRecords.GroupBy(x => x.BabyId))
            {
                List<string> dueToday = GetVaccineNames(babyRecords.Where(x => x.IsDueToday));
                List<string> dueSoon = GetVaccineNames(babyRecords.Where(x => x.IsDueSoon));

                string? vaccineTag = dueToday.Count > 0 ? FormatVaccineTag("Due today", dueToday)
                    : dueSoon.Count > 0 ? FormatVaccineTag("Due soon", dueSoon)
                    : null;

                if (vaccineTag is not null)
                {
                    vaccineTagsByBabyId[babyRecords.Key] = vaccineTag;
                }
            }

            return vaccineTagsByBabyId;
        }

        //A record whose vaccine isn't in the catalog has no name to show, so it's skipped
        private List<string> GetVaccineNames(IEnumerable<VaccinationRecordModel> records) =>
            records.Select(x => _vaccineCatalog.GetById(x.VaccineId)?.Name)
                .OfType<string>()
                .ToList();

        private static string FormatVaccineTag(string label, List<string> vaccineNames) =>
            vaccineNames.Count == 1 ? $"{label}: {vaccineNames[0]}" : $"{label}: {vaccineNames.Count} vaccines · check baby profile";

        //BabyModel has no change notification, so raising BabyProfiles (the same instance) wouldn't redraw a card's age.
        //Assigning the source again does; it replaces the binding, which only ever pointed at this collection. It blanks the list
        //for a moment and resets its scroll position, so it happens only when the day has changed since the cards were drawn,
        //checked when the page is shown again (appearing, resuming). Edits and removals reach the list as collection changes, and
        //the vaccine tags through VaccineTagsByBabyId.
        private void RefreshBabyCards()
        {
            DateTime today = DateTime.Today;

            if (today == _cardsDrawnOn)
            {
                return;
            }

            _cardsDrawnOn = today;
            BabyList.ItemsSource = null;
            BabyList.ItemsSource = BabyProfiles;
        }

        private void RefreshDashboardState()
        {
            VaccineTagsByBabyId = BuildVaccineTags();

            OnPropertyChanged(nameof(GreetingText));
            Dispatcher.Dispatch(LayOutGreeting); //A new greeting can be wider than the last one, with no size change to notice it
            OnPropertyChanged(nameof(VaccineTagsByBabyId));
            OnPropertyChanged(nameof(BabyProfiles));
            OnPropertyChanged(nameof(HasBabyProfiles));
            OnPropertyChanged(nameof(HasNoBabyProfiles));
            OnPropertyChanged(nameof(ProfileCountText));
            OnPropertyChanged(nameof(WeeklyAppointmentText));
            OnPropertyChanged(nameof(CompletedTaskText));
        }
    }
}
