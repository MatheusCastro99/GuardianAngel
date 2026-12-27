using GuardianAngel.Core.Collections;
using GuardianAngel.Core.Exceptions;
using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Interfaces.TaskList;
using GuardianAngel.Core.Models.TaskList;
using GuardianAngel.UI.Controls;
using GuardianAngel.UI.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace GuardianAngel.UI.Pages;

public partial class ChecklistPage : ContentPage
{
    private readonly ITaskListService _taskListService; //Dependency Injection for TaskListService
    private readonly IBabyProfileService _babyProfileService;
    private readonly IBabyFilterService _babyFilterService;
    private Guid? _selectedBabyFilterId;
    private bool _isUpdatingOrderingSwitches;

    //Task card layout, in device-independent units
    private const double SideBySideSpacing = 12; //Between the text and what sits beside it
    private const double MinTitleWidth = 280; //Narrower than this with all three beside it, and edit and delete go to the chip row
    private const double ChipRowButtonSpacing = 8;
    private const double StackedTopMargin = 4; //Between the text and the buttons under it
    private const double ChipTopMargin = 10;
    private const double TapTarget = 48; //The done box and each icon button, before a card can be measured
    private const double PagePadding = 40; //The page grid's Padding="20", on both sides
    private const double CardPadding = 32; //The card border's Padding="16", on both sides
    public ObservableCollection<TaskModel> TaskList { get; } = new(); //Will hold instances of TaskModel and AppointmentModel

    //Baby name lookup consumed by AssociatedBabyNameConverter. Replaced (not mutated) on every refresh so the
    //PropertyChanged notification re-evaluates each task card's baby label, including after a profile rename.
    public IReadOnlyDictionary<Guid, string> BabyNamesById { get; private set; } = new Dictionary<Guid, string>();

    //ICommand binding for delete and edit buttons on each task card
    public ICommand DeleteTaskCommand { get; }
    public ICommand EditTaskCommand { get; }

    public bool isPendingFirst { get; set; } = false; //Property bound to the PendingFirst switch on .xaml
    public bool isDateOrderEnabled { get; set; } = false;
    public ChecklistPage(ITaskListService taskListService, IBabyProfileService babyProfileService, IBabyFilterService babyFilterService)
    {
        InitializeComponent();

        //Initializes TaskList and Commands
        _taskListService = taskListService;
        _babyProfileService = babyProfileService;
        _babyFilterService = babyFilterService;
        DeleteTaskCommand = new Command<TaskModel>(async task => await DeleteTaskAsync(task));
        EditTaskCommand = new Command<TaskModel>(EditTask);
        _taskListService.Tasks.CollectionChanged += (_, _) => RefreshTaskList();
        _babyProfileService.BabyProfiles.CollectionChanged += (_, _) => RefreshTaskList();

        KeyboardFocusRing.Attach(PendingFirstSwitch, PendingFirstFocusRing);
        KeyboardFocusRing.Attach(DateOrderSwitch, DateOrderFocusRing);
        SwitchThumb.Attach(PendingFirstSwitch, PendingFirstThumb);
        SwitchThumb.Attach(DateOrderSwitch, DateOrderThumb);

#if WINDOWS
        //MAUI's default scrolls back to the first card on every change of the list
        TaskCards.ItemsUpdatingScrollMode = ItemsUpdatingScrollMode.KeepScrollOffset;
#endif

        BindingContext = this;
        RefreshTaskList();
    }

    //Method bound to the IsPendingFirstSwitch
    public void IsPendingFirstHandler(object? sender, ToggledEventArgs e)
    {
        if (_isUpdatingOrderingSwitches)
        {
            return;
        }

        SetOrderingState(
            pendingFirstEnabled: e.Value,
            dateOrderEnabled: false);

        ShowNewOrder();
    }

    public void IsDateOrderHandler(object? sender, ToggledEventArgs e)
    {
        if (_isUpdatingOrderingSwitches)
        {
            return;
        }

        SetOrderingState(
            pendingFirstEnabled: false,
            dateOrderEnabled: e.Value);

        ShowNewOrder();
    }

    //Method Bound to NewTask button on .xaml
    private async void onAddTaskClicked(object? sender, EventArgs e)
    {
        await ModalGuard.PushOnceAsync(Navigation, () => new AddTaskPage(_taskListService, _babyFilterService));
    }

    private async Task DeleteTaskAsync(TaskModel taskToDelete)
    {
        if (taskToDelete == null)
        {
            return;
        }

        //The trash icon sits right next to the edit icon, so a delete is confirmed first, same as deleting a baby profile
        bool isAppointment = taskToDelete is AppointmentModel;
        bool shouldDelete = await DisplayAlertAsync(
            isAppointment ? "Delete appointment?" : "Delete task?",
            isAppointment ? $"Remove {taskToDelete.TaskName} from your list and calendar?" : $"Remove {taskToDelete.TaskName} from your list?",
            "Delete",
            "Keep");

        if (!shouldDelete)
        {
            return;
        }

        try
        {
            await _taskListService.RemoveAsync(taskToDelete.Id);
            ToastService.Show(ToastKind.TaskDeleted);
        }
        catch (DbCommunicationException) //Nothing was removed, so the task is still on the list
        {
            await AlertService.ShowWriteFailedAsync(this, "Couldn't remove this task", "It's still on your list. Please try again in a moment.");
        }
    }

    //A task card reads: the text on the left, the done box and the edit and delete buttons on the right. On a narrow card (a phone) the
    //buttons beside the text would leave it a sliver, so edit and delete move to the priority chip row, on the right, and only the done
    //box stays beside the text. And when a word of the text (name or description) wouldn't fit beside what is left next to it (large
    //text), it would break mid-word, so the text takes the full width and that goes on its own row under it, to the right.
    //The grid keeps its three columns and three rows for good: only where the cells sit changes, so an unused row is empty and flat
    private void OnTaskRowSizeChanged(object? sender, EventArgs e)
    {
        if (sender is Grid row)
        {
            row.Dispatcher.Dispatch(() => LayOutTaskRow(row)); //Not inside the size change itself: see ChatPage.OnCubCardSizeChanged
        }
    }

    //A recycled card keeps its size when it is bound to another task, so no SizeChanged follows: lay it out again for the new text.
    //Dispatched, so the labels have their new text by then. A new card has no size yet: it is placed at once by the width rule, so it
    //is not drawn wide and then rearranged (Android), and the dispatched pass and the size change correct large text
    private void OnTaskRowBindingContextChanged(object? sender, EventArgs e)
    {
        if (sender is Grid row)
        {
            UndoMark.Clear(row); //A recycled card must not carry another task's mark

            if (row.Width <= 0)
            {
                PlaceNewTaskRow(row);
            }

            row.Dispatcher.Dispatch(() => LayOutTaskRow(row));
        }
    }

    //The text can't be measured before the card is on screen, so only the narrow or wide rule applies, from the width the card will get
    private void PlaceNewTaskRow(Grid row)
    {
        double pageWidth = Width > 0 ? Width : WindowWidth();
        double listWidth = TaskCards.Width > 0 ? TaskCards.Width : Math.Min(pageWidth - PagePadding, TaskCards.MaximumWidthRequest);

        if (listWidth <= 0)
        {
            return;
        }

        bool narrow = IsNarrowRow(listWidth - CardPadding, TapTarget, 2 * TapTarget);
        PlaceTaskRow(row, narrow, stacked: false);
    }

    //For a card placed before the list and the page have a width. Android's Window.Width may not be set yet, so there
    //the width is read from the activity
    private double WindowWidth()
    {
#if ANDROID
        return Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Resources?.Configuration?.ScreenWidthDp ?? 0;
#else
        return Window?.Width ?? 0;
#endif
    }

    private static bool IsNarrowRow(double rowWidth, double doneWidth, double editDeleteWidth) =>
        rowWidth - doneWidth - editDeleteWidth - SideBySideSpacing < MinTitleWidth;

    private static void LayOutTaskRow(Grid row)
    {
        if (row.Width <= 0)
        {
            return;
        }

        VerticalStackLayout text = row.Children.OfType<VerticalStackLayout>().First();
        CheckBox done = row.Children.OfType<CheckBox>().First();
        Grid editDelete = row.Children.OfType<Grid>().First();
        Label name = ((FlexLayout)text.Children[0]).Children.OfType<Label>().First();
        Label description = text.Children.OfType<Label>().First();

        double doneWidth = done.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
        editDelete.ColumnSpacing = 0; //Measured without the chip row's gap, so the same width decides every time
        double editDeleteWidth = editDelete.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
        bool narrow = IsNarrowRow(row.Width, doneWidth, editDeleteWidth);

        //Narrow: the edit and delete pair sits on the chip row, so only the done box is beside the text
        double besideWidth = narrow ? doneWidth : doneWidth + editDeleteWidth;
        double wordWidth = Math.Max(WordFit.WidestWord(name, row), WordFit.WidestWord(description, row));
        bool stacked = wordWidth > row.Width - besideWidth - SideBySideSpacing;

        PlaceTaskRow(row, narrow, stacked);
    }

    //Moves the card's cells to where the decision says
    private static void PlaceTaskRow(Grid row, bool narrow, bool stacked)
    {
        VerticalStackLayout text = row.Children.OfType<VerticalStackLayout>().First();
        CheckBox done = row.Children.OfType<CheckBox>().First();
        Grid editDelete = row.Children.OfType<Grid>().First();

        text.Margin = new Thickness(0, 0, stacked ? 0 : SideBySideSpacing, 0);
        Grid.SetColumnSpan(text, stacked ? 3 : 1);

        //The done box: beside the text, or under it to the right. Under the text on a wide card, it sits left of the edit and delete buttons
        Grid.SetRow(done, stacked ? 1 : 0);
        Grid.SetColumn(done, stacked && narrow ? 0 : 1);
        Grid.SetColumnSpan(done, stacked && narrow ? 3 : 1);
        done.Margin = new Thickness(0, stacked ? StackedTopMargin : 0, 0, 0);

        //Edit and delete: beside the text (wide), under it with the done box (wide and stacked), or on the chip row (narrow)
        editDelete.ColumnSpacing = narrow ? ChipRowButtonSpacing : 0; //Wide: each button's 13px padding already spaces them
        if (narrow)
        {
            Grid.SetRow(editDelete, 2);
            Grid.SetColumn(editDelete, 0);
            Grid.SetColumnSpan(editDelete, 3); //Spans the star column, so the chip row's width never widens the done box's column
            editDelete.HorizontalOptions = LayoutOptions.End;
            editDelete.Margin = new Thickness(0, ChipTopMargin, 0, 0); //The same top margin as the chip, so the two stay centred on each other
        }
        else
        {
            Grid.SetRow(editDelete, stacked ? 1 : 0);
            Grid.SetColumn(editDelete, 2);
            Grid.SetColumnSpan(editDelete, 1);
            editDelete.HorizontalOptions = LayoutOptions.Fill;
            editDelete.Margin = new Thickness(0, stacked ? StackedTopMargin : 0, 0, 0);
        }
    }

    //Persists completion through the service and shows companion-themed toast feedback when a task is completed.
    //The binding is OneWay, so the model only changes through the service. This event also fires when a row is
    //rendered; the model already matches the checkbox then, so only a real user tap gets past the check on it.
    private async void OnTaskCompletedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (sender is not CheckBox { BindingContext: TaskModel task } checkBox)
        {
            return;
        }

        if (task.IsCompleted == e.Value)
        {
            return;
        }

        ClearUndoMark(checkBox); //A new tap ends a mark still playing

        UndoMark? undoMark = e.Value ? null : UndoMark.Cover(checkBox); //Only a real tap gets here, so nothing else replays it

        if (!UndoMark.WaitsForSave)
        {
            undoMark?.Play(); //Runs beside the save
        }

        try
        {
            await _taskListService.SetCompletionAsync(task.Id, e.Value);
        }
        catch (DbCommunicationException)
        {
            //The model never changed, so clearing the tap's value makes the checkbox fall back to its binding, which is the
            //stored state. The CheckedChanged it raises stops at the check above. Reset before the alert, so the corrected
            //state is already visible behind it. Never assign IsChecked here: a value set from code outranks the OneWay
            //binding for good, and the recycled checkbox would then show the wrong state for other tasks.
            ClearUndoMark(checkBox);
            checkBox.ClearValue(CheckBox.IsCheckedProperty);
            await AlertService.ShowWriteFailedAsync(this, "Couldn't update this task", "The checkbox is back to how it was. Please try again in a moment.");
            return;
        }

        if (UndoMark.WaitsForSave)
        {
            undoMark?.Play();
        }

        if (e.Value)
        {
            ToastService.Show(ToastKind.TaskCompleted);
        }
    }

    //Never while the card is being bound to another task: MAUI is walking the row's children then, and removing one stops it
    //halfway, so the buttons after it keep the old task. OnTaskRowBindingContextChanged clears the mark once they are all bound
    private static void ClearUndoMark(CheckBox checkBox)
    {
        if (checkBox.Parent is Grid row)
        {
            UndoMark.Clear(row);
        }
    }

    private async void EditTask(TaskModel taskToEdit)
    {
        if (taskToEdit is null) return;

        //Checks task type to trigger right constructor on AddTaskPage
        await ModalGuard.PushOnceAsync(Navigation, () => taskToEdit is AppointmentModel appointmentToEdit
            ? new AddTaskPage(_taskListService, _babyFilterService, appointmentToEdit)
            : new AddTaskPage(_taskListService, _babyFilterService, taskToEdit));
    }

    private async void OnChecklistBabyFilterClicked(object? sender, EventArgs e)
    {
        Dictionary<string, Guid?> filterOptions = _babyFilterService.BuildOptions("All babies");

        string selectedOption = await DisplayActionSheetAsync("Filter checklist by baby", "Cancel", null, filterOptions.Keys.ToArray());

        if (string.IsNullOrEmpty(selectedOption) || selectedOption == "Cancel")
        {
            return;
        }

        _selectedBabyFilterId = filterOptions[selectedOption];
        ChecklistBabyFilterButton.Text = selectedOption;
        RefreshTaskList();
    }

    //For the two sort switches. When cards move one by one, Windows follows the card that was on top, which scrolls the switches
    //out of view, so there the list is emptied first and starts again from the top
    private void ShowNewOrder()
    {
#if WINDOWS
        TaskList.Clear();
#endif
        RefreshTaskList();
    }

    private void RefreshTaskList()
    {
        RefreshSelectedBabyFilterLabel();

        BabyNamesById = _babyProfileService.BabyProfiles.ToDictionary(profile => profile.Id, profile => profile.Name);
        OnPropertyChanged(nameof(BabyNamesById));

        List<TaskModel> visibleTasks = _taskListService
            .GetTasks(_selectedBabyFilterId, isPendingFirst, isDateOrderEnabled)
            .ToList();

        //Single-item changes matched by Id rather than clear and refill, so the list stays where the user scrolled to
        TaskList.UpdateByKey(visibleTasks, task => task.Id);
    }

    private void RefreshSelectedBabyFilterLabel()
    {
        (Guid? resolvedBabyId, string label) = _babyFilterService.ResolveSelection(_selectedBabyFilterId, "All babies");

        _selectedBabyFilterId = resolvedBabyId;
        ChecklistBabyFilterButton.Text = label;
    }

    private void SetOrderingState(bool pendingFirstEnabled, bool dateOrderEnabled)
    {
        _isUpdatingOrderingSwitches = true;

        isPendingFirst = pendingFirstEnabled;
        isDateOrderEnabled = dateOrderEnabled;

        PendingFirstSwitch.IsToggled = isPendingFirst;
        DateOrderSwitch.IsToggled = isDateOrderEnabled;

        _isUpdatingOrderingSwitches = false;
    }
}
