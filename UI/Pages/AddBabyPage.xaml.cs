using GuardianAngel.Core.Exceptions;
using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Models.Baby;
using GuardianAngel.Core.Services.Baby;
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

        HeaderTitleLabel.Text = "Edit baby profile";
        SaveButton.Text = "Update";

        NameEntry.Text = babyProfileOnEdit.Name;
        DateOfBirthPicker.Date = babyProfileOnEdit.DateOfBirth.Date;
        WeightEntry.Text = MeasurementInput.Format(babyProfileOnEdit.WeightInLbs);
        HeightEntry.Text = MeasurementInput.Format(babyProfileOnEdit.HeightInFt);
        LastFeedDatePicker.Date = babyProfileOnEdit.LastFeed?.Date;
        LastFeedTimePicker.Time = babyProfileOnEdit.LastFeed?.TimeOfDay;
        LastSleepDatePicker.Date = babyProfileOnEdit.LastSleep?.Date;
        LastSleepTimePicker.Time = babyProfileOnEdit.LastSleep?.TimeOfDay;
    }

    private void ApplyDefaultValues()
    {
        var now = DateTime.Now;
        var recentSleep = now.AddHours(-2);

        DateOfBirthPicker.Date = now.Date;
        LastFeedDatePicker.Date = now.Date;
        LastFeedTimePicker.Time = now.TimeOfDay;
        LastSleepDatePicker.Date = recentSleep.Date;
        LastSleepTimePicker.Time = recentSleep.TimeOfDay;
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
        await Navigation.PopModalAsync();
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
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
            await Navigation.PopModalAsync();
            ToastService.Show(ToastKind.BabyProfileCreated);
        }
        else
        {
            var updatedProfile = new BabyModel
            {
                Id = _babyProfileOnEdit.Id,
                Name = validatedProfile.Name,
                DateOfBirth = validatedProfile.DateOfBirth,
                WeightInLbs = validatedProfile.WeightInLbs,
                HeightInFt = validatedProfile.HeightInFt,
                LastFeed = validatedProfile.LastFeed,
                LastSleep = validatedProfile.LastSleep
            };
            await _babyProfileService.UpdateAsync(updatedProfile);
            await Navigation.PopModalAsync();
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

        if (!MeasurementInput.TryParse(WeightEntry.Text, out var weightInLbs) || weightInLbs > MaxWeightInLbs)
        {
            await DisplayAlertAsync("Invalid Weight", $"Please enter a valid weight in pounds. (Max: {MaxWeightInLbs})", "OK");
            return null;
        }

        if (!MeasurementInput.TryParse(HeightEntry.Text, out var heightInFt) || heightInFt > MaxHeightInFt)
        {
            await DisplayAlertAsync("Invalid Height", $"Please enter a valid height in feet. (Max: {MaxHeightInFt})", "OK");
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

        var lastFeed = CombineDateAndTime(lastFeedDate, LastFeedTimePicker.Time);
        var lastSleep = CombineDateAndTime(lastSleepDate, LastSleepTimePicker.Time);

        return new BabyModel
        {
            Name = NameEntry.Text.Trim(),
            DateOfBirth = CombineDateAndTime(dateOfBirth, TimeSpan.Zero),
            WeightInLbs = weightInLbs,
            HeightInFt = heightInFt,
            LastFeed = lastFeed,
            LastSleep = lastSleep
        };
    }

    private static DateTime CombineDateAndTime(DateTime date, TimeSpan? time)
    {
        var resolvedTime = time ?? TimeSpan.Zero;
        return DateTime.SpecifyKind(date.Date + resolvedTime, DateTimeKind.Local);
    }
}
