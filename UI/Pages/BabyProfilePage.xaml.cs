using GuardianAngel.Core.Exceptions;
using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Interfaces.Vaccine;
using GuardianAngel.Core.Models.Baby;
using GuardianAngel.Core.Models.Vaccine;
using GuardianAngel.UI.Services;

namespace GuardianAngel.UI.Pages;

//Read-only view of one baby, and the entry point for editing and deleting it. AddBabyPage stays the only editor (ADR-004).
public partial class BabyProfilePage : ContentPage
{
    private readonly IBabyProfileService _babyProfileService;
    private readonly IVaccineCatalog _vaccineCatalog;
    private readonly IVaccineService _vaccineService;
    private readonly Guid _babyId;
    private bool _hasAppeared;

    private const string DetailsAnimationName = "VaccineDetails";
    private const uint DetailsLength = 150;

    //What a vaccine row shows or is moving towards: a closing description is still visible until it gets there
    private static readonly BindableProperty IsRowOpenProperty =
        BindableProperty.CreateAttached("IsRowOpen", typeof(bool), typeof(BabyProfilePage), false);

    public BabyProfilePage(IBabyProfileService babyProfileService, IVaccineCatalog vaccineCatalog, IVaccineService vaccineService, Guid babyId)
    {
        InitializeComponent();

        _babyProfileService = babyProfileService;
        _vaccineCatalog = vaccineCatalog;
        _vaccineService = vaccineService;
        _babyId = babyId;

        ShowCurrentProfile();
        ShowVaccineDisclaimer();
        ShowVaccineStatus();
    }

    //One vaccine row in the Vaccines section: the catalog entry plus this baby's status for it, ready to display
    public sealed record VaccineRow(VaccineModel Vaccine, string PillText, string? StatusLine, bool IsPillHighlighted, bool IsDueSoon) //Highlighted = Complete or Current (green)
    {
        public string Name => Vaccine.Name;
        public string Description => Vaccine.Description;
        public bool HasStatusLine => StatusLine is not null;
        public bool HasPlainStatusLine => HasStatusLine && !IsDueSoon; //A due soon line shows with its pill instead
    }

    //Closing an editor brings this page back, so a saved profile or vaccine record shows here
    protected override void OnAppearing()
    {
        base.OnAppearing();

        ShowCurrentProfile();

        if (_hasAppeared) //The constructor has just filled the rows for the first appearing
        {
            ShowVaccineStatus();
        }

        _hasAppeared = true;
    }

    //A closing form is already off Android's modal stack while it still slides away, so a second Back would pop this page under it
    protected override bool OnBackButtonPressed() => ModalGuard.IsClosing || base.OnBackButtonPressed();

    //Found by Id every time (ADR-007): saving an edit replaces the cached instance, so a held reference would go stale
    private void ShowCurrentProfile()
    {
        BabyModel? babyProfile = _babyProfileService.BabyProfiles.FirstOrDefault(x => x.Id == _babyId);

        BindingContext = babyProfile;
        ShowUpdatedCaption(WeightUpdatedLabel, babyProfile?.WeightUpdatedOn);
        ShowUpdatedCaption(HeightUpdatedLabel, babyProfile?.HeightUpdatedOn);
    }

    //A measurement without a date shows no caption at all, rather than an empty line
    private static void ShowUpdatedCaption(Label caption, DateTime? updatedOn)
    {
        caption.IsVisible = updatedOn is not null;
        caption.Text = updatedOn is { } date ? $"Updated {FormatShortDate(date)}" : null;
    }

    //The catalog never changes, so its disclaimer is set once. The wording follows the disclaimer approved in #41.
    private void ShowVaccineDisclaimer()
    {
        VaccineDisclaimerLabel.Text = $"This list follows the {_vaccineCatalog.SourceName} ({_vaccineCatalog.SourceVersion}). " +
            "It's here to help you keep track, not to give medical advice. Please confirm timing and doses with your pediatrician.";
        VaccineLastReviewedLabel.Text = $"Last reviewed: {_vaccineCatalog.LastReviewed:MMMM yyyy}";
    }

    //Rebuilds every row in catalog order from this baby's records, so a record saved or removed in the editor shows on return
    private void ShowVaccineStatus()
    {
        Dictionary<Guid, VaccinationRecordModel> recordsByVaccineId = _vaccineService.GetRecordsForBaby(_babyId).ToDictionary(x => x.VaccineId);

        BindableLayout.SetItemsSource(VaccineList, CreateVaccineRows(_vaccineCatalog.Vaccines, recordsByVaccineId));
        BindableLayout.SetItemsSource(SeasonalVaccineList, CreateVaccineRows(_vaccineCatalog.RecurrentVaccines, recordsByVaccineId));

        //BindableLayout can keep the existing row views when the list is replaced, so an open row would stay open on return from the editor.
        //Every row starts collapsed instead (#196), and this also sets each chevron's screen-reader label
        foreach (Grid row in VaccineList.Children.Concat(SeasonalVaccineList.Children).OfType<Border>().Select(x => x.Content).OfType<Grid>())
        {
            SetVaccineRowOpen(row, false);
        }
    }

    private static List<VaccineRow> CreateVaccineRows(IEnumerable<VaccineModel> vaccines, Dictionary<Guid, VaccinationRecordModel> recordsByVaccineId) =>
        vaccines.Select(vaccine => CreateVaccineRow(vaccine, recordsByVaccineId.GetValueOrDefault(vaccine.Id))).ToList();

    //Status wording approved in #47, the due soon pill in #81, and the seasonal pill in #82. A record with no dose given yet still reads
    //"Not started", and overdue is a gentle reminder, not an alarm. A seasonal vaccine is never complete: it reads "Current" or its last shot.
    private static VaccineRow CreateVaccineRow(VaccineModel vaccine, VaccinationRecordModel? record)
    {
        if (record is null)
        {
            return new VaccineRow(vaccine, "Not started", null, false, false);
        }

        if (record.IsCompleted)
        {
            return new VaccineRow(vaccine, "Complete", null, true, false);
        }

        string pillText = record.CompletedDoses == 0 ? "Not started"
            : record.IsCurrent ? "Current"
            : !vaccine.IsRecurrent ? $"{record.CompletedDoses} of {record.TotalDoses}"
            : record.LastAdministered is { } lastAdministered ? $"Last: {FormatShortDate(lastAdministered.Date)}"
            : "Not started";

        string? statusLine = record.NextDose?.Date switch
        {
            null => null,
            DateTime nextDose when record.IsOverdue => $"Due since {FormatShortDate(nextDose)} · check with your pediatrician",
            DateTime when record.IsDueToday => "Due today",
            DateTime nextDose => $"Next dose: {FormatShortDate(nextDose)}"
        };

        return new VaccineRow(vaccine, pillText, statusLine, record.IsCurrent, record.IsDueSoon);
    }

    //The year only shows when it isn't this year
    private static string FormatShortDate(DateTime date) =>
        date.Year == DateTime.Today.Year ? date.ToString("MMM d") : date.ToString("MMM d, yyyy");

    private async void OnViewScheduleClicked(object? sender, EventArgs e)
    {
        bool opened;

        try
        {
            opened = await Browser.Default.OpenAsync(_vaccineCatalog.SourceUrl, BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception) //Platforms throw different exceptions when no browser can take the link; all of them mean it didn't open
        {
            opened = false;
        }

        if (!opened)
        {
            await AlertService.ShowLinkFailedAsync(this, _vaccineCatalog.SourceUrl);
        }
    }

    //A vaccine row reads: name, pencil, chevron, divider, status pill. When the name's longest word wouldn't fit beside the rest (a narrow phone,
    //or large text) the word would break mid-word, so the pill moves under the name and the divider goes, while the pencil and chevron stay beside the name. Names that fit keep the row as is
    private void OnVaccineRowSizeChanged(object? sender, EventArgs e)
    {
        if (sender is not Grid row || row.Width <= 0)
        {
            return;
        }

        Label name = row.Children.OfType<Label>().First();
        Border pill = row.Children.OfType<Border>().First();
        ImageButton pencil = row.Children.OfType<ImageButton>().First(x => x.ClassId == "Pencil");
        ImageButton chevron = row.Children.OfType<ImageButton>().First(x => x.ClassId == "Chevron");
        BoxView divider = row.Children.OfType<BoxView>().First();
        VerticalStackLayout status = row.Children.OfType<VerticalStackLayout>().First();

        double wordWidth = WordFit.WidestWord(name, row);
        double pillWidth = pill.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
        double room = row.Width - pencil.WidthRequest - chevron.WidthRequest - divider.WidthRequest - pillWidth - 4 * row.ColumnSpacing - name.Margin.HorizontalThickness;
        bool stacked = wordWidth > room;

        row.ColumnDefinitions = stacked ? Columns("*", "Auto", "Auto") : Columns("*", "Auto", "Auto", "Auto", "Auto");
        row.RowDefinitions = stacked ? Rows("Auto", "Auto", "Auto") : Rows("Auto", "Auto");

        Grid.SetColumn(pill, stacked ? 0 : 4);
        Grid.SetRow(pill, stacked ? 1 : 0);
        pill.HorizontalOptions = stacked ? LayoutOptions.Start : LayoutOptions.Fill;
        divider.IsVisible = !stacked;
        Grid.SetRow(status, stacked ? 2 : 1);
        Grid.SetColumnSpan(status, stacked ? 3 : 5);
    }

    private static ColumnDefinitionCollection Columns(params string[] lengths)
    {
        var columns = new ColumnDefinitionCollection();

        foreach (string length in lengths)
        {
            columns.Add(new ColumnDefinition(length == "*" ? GridLength.Star : GridLength.Auto));
        }

        return columns;
    }

    private static RowDefinitionCollection Rows(params string[] lengths)
    {
        var rows = new RowDefinitionCollection();

        foreach (string length in lengths)
        {
            rows.Add(new RowDefinition(length == "*" ? GridLength.Star : GridLength.Auto));
        }

        return rows;
    }

    //Shows or hides this row's description. The open state lives in the row only, and every row is collapsed again on each appearing
    private void OnVaccineDetailsClicked(object? sender, EventArgs e)
    {
        if (sender is not ImageButton { Parent: Grid row })
        {
            return;
        }

        SetVaccineRowOpen(row, !(bool)row.GetValue(IsRowOpenProperty), animate: true);
    }

    //The one place a row's open state is drawn: the description, the chevron's turn and its screen-reader label. It moves only
    //when the parent asked (animate); a page that opens or refreshes shows the end state at once
    private static void SetVaccineRowOpen(Grid row, bool open, bool animate = false)
    {
        if (row.BindingContext is not VaccineRow vaccineRow)
        {
            return;
        }

        ImageButton chevron = row.Children.OfType<ImageButton>().First(x => x.ClassId == "Chevron");
        Label description = row.Children.OfType<VerticalStackLayout>().First().Children.OfType<Label>().First(x => x.ClassId == "Description");

        row.SetValue(IsRowOpenProperty, open);
        SemanticProperties.SetDescription(chevron, open ? $"Hide about {vaccineRow.Name}" : $"Show about {vaccineRow.Name}");

        description.AbortAnimation(DetailsAnimationName); //A second tap turns the motion round from where it is

        if (animate)
        {
            MoveVaccineDetails(description, chevron, open);
        }
        else
        {
            RestVaccineDetails(description, chevron, open);
        }
    }

    //The description's height and opacity and the chevron's turn move together, from wherever they are now
    private static void MoveVaccineDetails(Label description, ImageButton chevron, bool open)
    {
        double fromHeight = !description.IsVisible ? 0
            : description.HeightRequest >= 0 ? description.HeightRequest : description.Height;
        double fromOpacity = description.IsVisible ? description.Opacity : 0;

        description.HeightRequest = -1; //So the measure below is the description's own height
        description.IsVisible = true;

        double width = (description.Parent as VisualElement)?.Width ?? 0;
        double fullHeight = description.Measure(width > 0 ? width : double.PositiveInfinity, double.PositiveInfinity).Height;

        description.HeightRequest = fromHeight;
        description.Opacity = fromOpacity;

        double progress = 0;
        var motion = new Animation();
        motion.Add(0, 1, new Animation(value => progress = value));
        motion.Add(0, 1, new Animation(value => description.HeightRequest = value, fromHeight, open ? fullHeight : 0));
        motion.Add(0, 1, new Animation(value => description.Opacity = value, fromOpacity, open ? 1 : 0));
        motion.Add(0, 1, new Animation(value => chevron.Rotation = value, chevron.Rotation, open ? 180 : 0));
        //With system animations off MAUI reports a finished motion as cancelled, so the progress reached decides
        motion.Commit(description, DetailsAnimationName, length: DetailsLength, easing: Easing.CubicOut, finished: (_, _) =>
        {
            if (progress >= 1)
            {
                RestVaccineDetails(description, chevron, open);
            }
        });
    }

    private static void RestVaccineDetails(Label description, ImageButton chevron, bool open)
    {
        description.IsVisible = open;
        description.HeightRequest = -1;
        description.Opacity = 1;
        chevron.Rotation = open ? 180 : 0;
    }

    private async void OnVaccineTapped(object? sender, TappedEventArgs e) => await OpenVaccineRecordAsync(sender);

    private async void OnOpenRecordClicked(object? sender, EventArgs e) => await OpenVaccineRecordAsync(sender);

    //Opens the record editor for the vaccine's row: a new record if this baby has none for it yet, otherwise the existing one.
    //The record is looked up by baby and vaccine Id at tap time (ADR-007), so a record saved a moment ago is found.
    private async Task OpenVaccineRecordAsync(object? sender)
    {
        if (sender is not BindableObject { BindingContext: VaccineRow { Vaccine: var vaccine } } || BindingContext is not BabyModel babyProfile)
        {
            return;
        }

        VaccinationRecordModel? record = _vaccineService.GetRecordsForBaby(_babyId).FirstOrDefault(x => x.VaccineId == vaccine.Id);

        await ModalGuard.PushOnceAsync(Navigation, () => new AddVaccineRecordPage(_vaccineService, vaccine, _babyId, babyProfile.Name, record));
    }

    private async void OnEditClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not BabyModel babyProfile)
        {
            return;
        }

        await ModalGuard.PushOnceAsync(Navigation, () => new AddBabyPage(_babyProfileService, babyProfile));
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not BabyModel babyProfile)
        {
            return;
        }

        bool shouldDelete = await DisplayAlertAsync(
            "Delete profile?",
            $"Remove {babyProfile.Name}'s profile? The vaccine records saved with it will be deleted too, and this can't be undone. Tasks and appointments stay on your lists.",
            "Delete",
            "Keep");

        if (!shouldDelete)
        {
            return;
        }

        try
        {
            await _babyProfileService.RemoveAsync(babyProfile.Id);
        }
        catch (DbCommunicationException) //Nothing was removed, including the links from its tasks, so the profile stays open
        {
            await AlertService.ShowWriteFailedAsync(this, $"Couldn't remove {babyProfile.Name}'s profile", "The profile and its linked tasks haven't changed. Please try again in a moment.");
            return;
        }

        //The baby no longer exists, so the user goes back to MainPage instead of staying on its profile
        await Navigation.PopAsync();
        ToastService.Show(ToastKind.BabyProfileDeleted);
    }
}
