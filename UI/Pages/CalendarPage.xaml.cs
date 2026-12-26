using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Interfaces.TaskList;
using GuardianAngel.Core.Models.TaskList;
using GuardianAngel.UI.Services;
using Syncfusion.Maui.DataSource.Extensions;
using Syncfusion.Maui.Scheduler;
using System.Collections.ObjectModel;
using System.Globalization;


namespace GuardianAngel.UI.Pages;

public partial class CalendarPage : ContentPage
{
    public DateTime? SelectedDate { get; set; } = DateTime.Today;
    private readonly ITaskListService _taskListService; //Dependency Injection for TaskListService
    private readonly IBabyProfileService _babyProfileService;
    private readonly IBabyFilterService _babyFilterService;
    private Guid? _selectedBabyFilterId;
    public ObservableCollection<AppointmentModel>? TaskList { get; private set; }//Will hold instances of AppointmentModel

    public CalendarPage(ITaskListService taskListService, IBabyProfileService babyProfileService, IBabyFilterService babyFilterService)
    {
        InitializeComponent();

        //The scheduler starts its week on Sunday unless told otherwise. Home's week count follows the culture too
        Calendar.FirstDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;

        //The leading space is for screen readers: a time cell's name joins the date and this text with nothing between (#231)
        Calendar.DaysView.TimeFormat = " h tt";

        Calendar.DisplayDate = GridTopFor(DateTime.Now);

        _taskListService = taskListService;
        _babyProfileService = babyProfileService;
        _babyFilterService = babyFilterService;
        _taskListService.Tasks.CollectionChanged += (s, e) => //Subscribe to the CollectionChanged event of the TaskListService's Tasks collection
        {
            CalendarRefresh();
        };
        _babyProfileService.BabyProfiles.CollectionChanged += (s, e) =>
        {
            CalendarRefresh();
        };

        CalendarRefresh();

        BindingContext = this;
    }

    //The Syncfusion brushes are copied by value, so the Calendar reads the palette again when it appears (a switch made on another
    //tab) and, while it is shown, when the palette changes (on Windows the switch sits on the tab row, beside the Calendar)
    protected override void OnAppearing()
    {
        base.OnAppearing();
        PaletteService.Changed -= OnPaletteChanged;
        PaletteService.Changed += OnPaletteChanged;
        CalendarRefresh();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        PaletteService.Changed -= OnPaletteChanged;
    }

    private void OnPaletteChanged(object? sender, EventArgs e) => CalendarRefresh();

    private void CalendarRefresh()
    {
        RefreshSelectedBabyFilterLabel();
        ApplyPaletteColors();

        Color? appointmentFill = GetPaletteColor("GuardianAngelAccent");
        Color? appointmentText = GetPaletteColor("GuardianAngelText");

        TaskList = _taskListService.GetAppointments(_selectedBabyFilterId).ToObservableCollection(); //Update TaskList with the latest appointments

        var schedulerAppointments = new ObservableCollection<SchedulerAppointment>(
            _taskListService.GetAppointments(_selectedBabyFilterId)   //Filter instances of tasks in _taskListService that are AppointmentModels
            .Select(appt =>                                             //Then, for each appt filtered, creates a SchedulerAppointment counterpart
            {
                var schedulerAppointment = new SchedulerAppointment
                {
                    Id = appt.Id,
                    Subject = appt.TaskName,
                    StartTime = appt.SchedulerStartTime,
                    EndTime = appt.SchedulerEndTime,
                    Location = appt.AppointmentLocation
                };

                //A missing palette key leaves Syncfusion's default colours
                if (appointmentFill is not null) schedulerAppointment.Background = new SolidColorBrush(appointmentFill);
                if (appointmentText is not null) schedulerAppointment.TextColor = appointmentText;

                return schedulerAppointment;
            }));

        Calendar.AppointmentsSource = schedulerAppointments; //Actual Binding for sfScheduler
    }

    private static Color? GetPaletteColor(string key) =>
        Application.Current?.Resources.TryGetValue(key, out object? value) == true ? value as Color : null;

    //Syncfusion's setting objects may not follow a palette swap by DynamicResource, so the header and today brushes are set here.
    //A missing key leaves Syncfusion's default.
    private void ApplyPaletteColors()
    {
        if (GetPaletteColor("GuardianAngelSurface") is Color headerFill)
        {
            Calendar.HeaderView.Background = new SolidColorBrush(headerFill);
        }

        if (GetPaletteColor("PrimaryDark") is Color primaryDark)
        {
            Calendar.TodayHighlightBrush = new SolidColorBrush(primaryDark);

            //The selected cell's border is Syncfusion's purple by default
            Calendar.CellSelectionView ??= new SchedulerCellSelectionView();
            Calendar.CellSelectionView.Stroke = new SolidColorBrush(primaryDark);
        }
    }

    private void OnCalendarBackClicked(object? sender, EventArgs e) => Calendar.Backward();

    private void OnCalendarForwardClicked(object? sender, EventArgs e) => Calendar.Forward();

    //Today lands where opening does, at the current week and the same place in the grid
    private void OnCalendarTodayClicked(object? sender, EventArgs e) => Calendar.DisplayDate = GridTopFor(DateTime.Now);

    //The time at the top of the grid: DisplayDate also sets the scroll position. The 75 minute lead keeps the current hour's label
    //and anything under way in view (#231)
    private static DateTime GridTopFor(DateTime now)
    {
        DateTime top = now.AddMinutes(-75);
        if (top.Date == now.Date) return top;

        //Never the day before, which can be in the previous week. The offset grows with the clock (45 s at most, under 1 dp), so a
        //second press of Today does not set an equal value, which a bindable property ignores
        return now.Date + now.TimeOfDay / 100;
    }

    private async void OnCalendarBabyFilterClicked(object? sender, EventArgs e)
    {
        Dictionary<string, Guid?> filterOptions = _babyFilterService.BuildOptions("All babies");

        string selectedOption = await DisplayActionSheetAsync("Filter calendar by baby", "Cancel", null, filterOptions.Keys.ToArray());

        if (string.IsNullOrEmpty(selectedOption) || selectedOption == "Cancel")
        {
            return;
        }

        _selectedBabyFilterId = filterOptions[selectedOption];
        CalendarBabyFilterButton.Text = selectedOption;
        CalendarRefresh();
    }

    private void RefreshSelectedBabyFilterLabel()
    {
        (Guid? resolvedBabyId, string label) = _babyFilterService.ResolveSelection(_selectedBabyFilterId, "All babies");

        _selectedBabyFilterId = resolvedBabyId;
        CalendarBabyFilterButton.Text = label;
    }

    //On a phone a single tap on an appointment opens its editor: a double tap is hard to land on a 46 dp wide block and nothing
    //on screen says to try it. Elsewhere the double tap stays the only way, so a stray click does not open the editor.
    private async void OnCalendarTapped(object? sender, SchedulerTappedEventArgs e)
    {
        if (DeviceInfo.Platform != DevicePlatform.Android || !e.Element.ToString().Equals("Appointment")) return;

        await EditTappedAppointment(e.Appointments);
    }

    private async void OnCalendarDoubleTapped(object? sender, SchedulerDoubleTappedEventArgs e)
    {
        if (e.Element.ToString().Equals("Appointment")) //Editing an existing appointment through Calendar
        {
            //On Android the single tap already opened the editor, so the double tap must not open a second one
            if (DeviceInfo.Platform != DevicePlatform.Android)
            {
                await EditTappedAppointment(e.Appointments);
            }
        }
        else                                            //Creating a new appointment through Calendar
        {
            await AddNewAppointment(e.Date);
        }
    }

    private async Task EditTappedAppointment(IEnumerable<object>? tappedAppointments)
    {
        var schedulerAppointment = tappedAppointments?.FirstOrDefault() as SchedulerAppointment;
        if (schedulerAppointment is null) return;

        var appointmentToEdit = _taskListService.GetAppointments()
            .FirstOrDefault(appt => appt.Id.Equals(schedulerAppointment.Id)); //Retrieve first appointment from TaskListService that
                                                                              //matches the Id of the tapped SchedulerAppointment
        if (appointmentToEdit != null)
        {
            await EditAppointment(appointmentToEdit);
        }
    }

    private async Task AddNewAppointment(DateTime? AppointmentDate) //Triggers AddTaskPage Modal with the specified DateTime from event handler
    {
        await ModalGuard.PushOnceAsync(Navigation, () => new AddTaskPage(_taskListService, _babyFilterService, AppointmentDate));
    }

    private async Task EditAppointment(AppointmentModel appointmentToEdit) //Triggers AddTaskPage Modal with the specified AppointmentModel
    {                                                                       //from event handler
        if (appointmentToEdit is null) return;
        await ModalGuard.PushOnceAsync(Navigation, () => new AddTaskPage(_taskListService, _babyFilterService, appointmentToEdit));
    }
}