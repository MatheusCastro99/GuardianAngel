using GuardianAngel.Core.Exceptions;
using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Models.Baby;
using GuardianAngel.Core.Services.Baby;
using GuardianAngel.UI.Controls;
using GuardianAngel.UI.Services;

namespace GuardianAngel.UI.Pages;

public partial class AddBabyPage : ContentPage
{
    private readonly IBabyProfileService _babyProfileService;
    private readonly BabyModel? _babyProfileOnEdit;

    //Far above any baby on purpose: the ceilings only catch typos (an extra digit, a missing decimal point)
    private const double MaxWeightInLbs = 300;
    private const double MaxHeightInFt = 10;

    public AddBabyPage(IBabyProfileService babyProfileService)
    {
        InitializeComponent();

        _babyProfileService = babyProfileService;
        ApplyDefaultValues();
    }

    public AddBabyPage(IBabyProfileService babyProfileService, BabyModel babyProfileOnEdit)
    {
        InitializeComponent();

        _babyProfileService = babyProfileService;
        _babyProfileOnEdit = babyProfileOnEdit;
        ApplyDefaultValues(); //They stay for a feed or sleep the profile doesn't have

        HeaderTitleLabel.Text = "Edit baby profile";
        SaveButton.Text = "Update";

        NameEntry.Text = babyProfileOnEdit.Name;
        DateOfBirthPicker.Date = babyProfileOnEdit.DateOfBirth.Date;
        WeightEntry.Text = MeasurementInput.Format(babyProfileOnEdit.WeightInLbs);
        HeightEntry.Text = MeasurementInput.Format(babyProfileOnEdit.HeightInFt);
        NotBornCheckBox.IsChecked = !babyProfileOnEdit.IsBorn;
        SexOption(babyProfileOnEdit.Sex).IsChecked = true;

        if (babyProfileOnEdit.LastFeed is { } lastFeed)
        {
            LastFeedDatePicker.Date = lastFeed.Date;
            LastFeedTimePicker.Time = lastFeed.TimeOfDay;
        }

        if (babyProfileOnEdit.LastSleep is { } lastSleep)
        {
            LastSleepDatePicker.Date = lastSleep.Date;
            LastSleepTimePicker.Time = lastSleep.TimeOfDay;
        }
    }

    private void ApplyDefaultValues()
    {
        var now = DateTime.Now;
        var recentSleep = now.AddHours(-2);

        DateOfBirthPicker.Date = now.Date;
        UnknownSexOption.IsChecked = true;
        LastFeedDatePicker.Date = now.Date;
        LastFeedTimePicker.Time = now.TimeOfDay;
        LastSleepDatePicker.Date = recentSleep.Date;
        LastSleepTimePicker.Time = recentSleep.TimeOfDay;
    }

    private RadioButton SexOption(BabySex sex) => sex switch
    {
        BabySex.Girl => GirlOption,
        BabySex.Boy => BoyOption,
        _ => UnknownSexOption
    };

    private BabySex SelectedSex =>
        GirlOption.IsChecked ? BabySex.Girl
        : BoyOption.IsChecked ? BabySex.Boy
        : BabySex.Unknown;

    //The date means the due date while the box is ticked, and the fields that need a born baby are hidden.
    //The date and whatever was typed are kept, so ticking the box by mistake loses nothing
    private void OnNotBornCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        string dateName = e.Value ? "Due date" : "Date of birth";

        DateOfBirthLabel.Text = dateName;
        SemanticProperties.SetHint(DateOfBirthPicker, dateName);
        BornDetails.IsVisible = !e.Value;
    }

    //The label is part of the checkbox's tap target
    private void OnNotBornLabelTapped(object? sender, TappedEventArgs e)
    {
        NotBornCheckBox.IsChecked = !NotBornCheckBox.IsChecked;
    }

    //Two-cell form rows stack when a cell is too wide for its half of the row (large text)
    private void OnPairSizeChanged(object? sender, EventArgs e)
    {
        if (sender is Grid grid)
        {
            CrowdedGrid.LayOut(grid);
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await ModalGuard.CloseOnceAsync(this);
    }

    //Android's Back closes the form the same guarded way as Cancel
    protected override bool OnBackButtonPressed()
    {
        _ = ModalGuard.CloseOnceAsync(this);
        return true;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
#if WINDOWS
        //Without this the disabled button hands focus to the name field, and the form scrolls to it
        if (SaveButton.Handler?.PlatformView is Microsoft.UI.Xaml.FrameworkElement nativeSaveButton)
        {
            nativeSaveButton.AllowFocusWhenDisabled = true;
        }
#endif

        SaveButton.IsEnabled = false; //Blocks a second tap from saving twice while the save is in flight

        try
        {
            await SaveProfile();
        }
        catch (DbCommunicationException) //Nothing was saved and the modal stays open, so the user can retry without retyping
        {
            //Only reachable after validation, so the name is never empty here
            await AlertService.ShowWriteFailedAsync(this, $"Couldn't save {NameEntry.Text.Trim()}'s profile", "Everything you entered is still here. Please try again in a moment.");
        }
        finally
        {
            SaveButton.IsEnabled = true;
            SavedMark.ClearIfOpen(SaveButton, this);
        }
    }

    private async Task SaveProfile()
    {
        var validatedProfile = await ValidateForm();

        if (validatedProfile is null)
        {
            return;
        }

        if (_babyProfileOnEdit is null)
        {
            await _babyProfileService.AddAsync(validatedProfile);
            await SavedMark.PlayOverAsync(SaveButton);
            await ModalGuard.CloseOnceAsync(this);
            ToastService.Show(ToastKind.BabyProfileCreated);
        }
        else
        {
            var updatedProfile = new BabyModel
            {
                Id = _babyProfileOnEdit.Id,
                Name = validatedProfile.Name,
                DateOfBirth = validatedProfile.DateOfBirth,
                Sex = validatedProfile.Sex,
                IsExpected = validatedProfile.IsExpected,
                WeightInLbs = validatedProfile.WeightInLbs,
                HeightInFt = validatedProfile.HeightInFt,
                LastFeed = validatedProfile.LastFeed,
                LastSleep = validatedProfile.LastSleep
            };
            await _babyProfileService.UpdateAsync(updatedProfile);
            await SavedMark.PlayOverAsync(SaveButton);
            await ModalGuard.CloseOnceAsync(this);
            ToastService.Show(ToastKind.BabyProfileUpdated);
        }
    }

    private async Task<BabyModel?> ValidateForm()
    {
        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            await DisplayAlertAsync("Required Field Missing", "Please add your baby's name.", "OK");
            return null;
        }

        if (DateOfBirthPicker.Date is not { } dateOfBirth)
        {
            await DisplayAlertAsync("Required Field Missing", "Please pick your baby's date of birth.", "OK");
            return null;
        }

        var profile = new BabyModel
        {
            Name = NameEntry.Text.Trim(),
            DateOfBirth = CombineDateAndTime(dateOfBirth, TimeSpan.Zero),
            Sex = SelectedSex,
            IsExpected = NotBornCheckBox.IsChecked
        };

        if (profile.IsExpected) //The hidden fields aren't read
        {
            return profile;
        }

        if (profile.DateOfBirth.Date > DateTime.Today)
        {
            await DisplayAlertAsync("That date is still ahead", "Pick the day your baby was born, or tick “Not born yet”.", "OK");
            return null;
        }

        if (!MeasurementInput.TryParse(WeightEntry.Text, out var weightInLbs) || weightInLbs > MaxWeightInLbs)
        {
            await DisplayAlertAsync("Invalid Weight", $"Please enter a valid weight in pounds, or leave it empty. (Max: {MaxWeightInLbs})", "OK");
            return null;
        }

        if (!MeasurementInput.TryParse(HeightEntry.Text, out var heightInFt) || heightInFt > MaxHeightInFt)
        {
            await DisplayAlertAsync("Invalid Height", $"Please enter a valid height in feet, or leave it empty. (Max: {MaxHeightInFt})", "OK");
            return null;
        }

        if (LastFeedDatePicker.Date is not { } lastFeedDate)
        {
            await DisplayAlertAsync("Required Field Missing", "Please pick a date for the last feed.", "OK");
            return null;
        }

        if (LastSleepDatePicker.Date is not { } lastSleepDate)
        {
            await DisplayAlertAsync("Required Field Missing", "Please pick a date for the last sleep.", "OK");
            return null;
        }

        profile.WeightInLbs = weightInLbs;
        profile.HeightInFt = heightInFt;
        profile.LastFeed = CombineDateAndTime(lastFeedDate, LastFeedTimePicker.Time);
        profile.LastSleep = CombineDateAndTime(lastSleepDate, LastSleepTimePicker.Time);

        return profile;
    }

    private static DateTime CombineDateAndTime(DateTime date, TimeSpan? time)
    {
        var resolvedTime = time ?? TimeSpan.Zero;
        return DateTime.SpecifyKind(date.Date + resolvedTime, DateTimeKind.Local);
    }
}
