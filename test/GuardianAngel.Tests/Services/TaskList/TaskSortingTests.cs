using GuardianAngel.Core.Models.TaskList;
using GuardianAngel.Tests.Infrastructure;

namespace GuardianAngel.Tests.Services.TaskList
{
    //The orders the checklist can show. GetTasks returns a sorted view and leaves the cache alone; the Organize methods
    //reorder the cache itself.
    public class TaskSortingTests : DatabaseTest
    {
        private static AppointmentModel AppointmentInDays(string name, int days, int priority, int startHour = 9) =>
            new("Riverside Clinic", DateTime.Today.AddDays(days), new TimeSpan(startHour, 0, 0), new TimeSpan(startHour, 30, 0), priority, name, "");

        private static string[] Names(IEnumerable<TaskModel> tasks) => tasks.Select(x => x.TaskName).ToArray();

        [Fact]
        public async Task GetTasks_Default_OrdersByHighestPriority()
        {
            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(TestData.Task("Low", priority: 1));
            await services.Tasks.AddAsync(TestData.Task("High", priority: 5));
            await services.Tasks.AddAsync(TestData.Task("Medium", priority: 3));

            Assert.Equal(["High", "Medium", "Low"], Names(services.Tasks.GetTasks()));
        }

        [Fact]
        public async Task GetTasks_PendingFirst_PutsCompletedLastAndKeepsPriorityWithinEachGroup()
        {
            TaskModel doneHigh = TestData.Task("Done high", priority: 5);
            TaskModel doneLow = TestData.Task("Done low", priority: 1);

            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(doneHigh);
            await services.Tasks.AddAsync(TestData.Task("Pending low", priority: 2));
            await services.Tasks.AddAsync(doneLow);
            await services.Tasks.AddAsync(TestData.Task("Pending high", priority: 4));
            await services.Tasks.SetCompletionAsync(doneHigh.Id, true);
            await services.Tasks.SetCompletionAsync(doneLow.Id, true);

            Assert.Equal(["Pending high", "Pending low", "Done high", "Done low"], Names(services.Tasks.GetTasks(pendingFirst: true)));
        }

        [Fact]
        public async Task GetTasks_OrderByUpcomingDate_PutsUpcomingAppointmentsThenTasksThenPastOnes()
        {
            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(TestData.Task("Task low", priority: 1));
            await services.Tasks.AddAsync(AppointmentInDays("Next month", days: 30, priority: 5));
            await services.Tasks.AddAsync(TestData.Task("Task high", priority: 4));
            await services.Tasks.AddAsync(AppointmentInDays("Tomorrow", days: 1, priority: 1));
            await services.Tasks.AddAsync(AppointmentInDays("Last week", days: -7, priority: 3));

            Assert.Equal(["Tomorrow", "Next month", "Task high", "Task low", "Last week"], Names(services.Tasks.GetTasks(orderByUpcomingDate: true)));
        }

        [Fact]
        public async Task GetTasks_OrderByUpcomingDate_SameDay_OrdersByStartTimeBeforePriority()
        {
            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(AppointmentInDays("Afternoon", days: 2, priority: 5, startHour: 15));
            await services.Tasks.AddAsync(AppointmentInDays("Morning", days: 2, priority: 1, startHour: 8));

            Assert.Equal(["Morning", "Afternoon"], Names(services.Tasks.GetTasks(orderByUpcomingDate: true)));
        }

        //"Past" is by day: an appointment whose start time has passed stays upcoming until its day is over
        [Fact]
        public async Task GetTasks_OrderByUpcomingDate_TodaysAppointment_IsUpcoming()
        {
            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(TestData.Task("Task", priority: 5));
            await services.Tasks.AddAsync(AppointmentInDays("Tomorrow", days: 1, priority: 1));
            await services.Tasks.AddAsync(AppointmentInDays("Today at midnight", days: 0, priority: 1, startHour: 0));

            Assert.Equal(["Today at midnight", "Tomorrow", "Task"], Names(services.Tasks.GetTasks(orderByUpcomingDate: true)));
        }

        [Fact]
        public async Task GetTasks_OrderByUpcomingDate_CompletedFutureAppointment_GoesAfterTheTasks()
        {
            AppointmentModel done = AppointmentInDays("Done next week", days: 7, priority: 5);

            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(done);
            await services.Tasks.AddAsync(TestData.Task("Task", priority: 1));
            await services.Tasks.AddAsync(AppointmentInDays("Open next month", days: 30, priority: 1));
            await services.Tasks.SetCompletionAsync(done.Id, true);

            Assert.Equal(["Open next month", "Task", "Done next week"], Names(services.Tasks.GetTasks(orderByUpcomingDate: true)));
        }

        [Fact]
        public async Task GetTasks_OrderByUpcomingDate_PastAppointments_AreMostRecentFirst()
        {
            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(AppointmentInDays("Last month", days: -30, priority: 5));
            await services.Tasks.AddAsync(AppointmentInDays("Yesterday morning", days: -1, priority: 5, startHour: 8));
            await services.Tasks.AddAsync(AppointmentInDays("Yesterday afternoon", days: -1, priority: 1, startHour: 15));

            Assert.Equal(["Yesterday afternoon", "Yesterday morning", "Last month"], Names(services.Tasks.GetTasks(orderByUpcomingDate: true)));
        }

        [Fact]
        public async Task GetTasks_OrderByUpcomingDate_AppointmentWithNoDate_SortsWithTheTasks()
        {
            AppointmentModel undated = AppointmentInDays("No date", days: 1, priority: 3);

            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(TestData.Task("Task low", priority: 1));
            await services.Tasks.AddAsync(AppointmentInDays("Tomorrow", days: 1, priority: 1));
            await services.Tasks.AddAsync(undated);
            undated.AppointmentDate = null;

            Assert.Equal(["Tomorrow", "No date", "Task low"], Names(services.Tasks.GetTasks(orderByUpcomingDate: true)));
        }

        [Fact]
        public async Task GetTasks_OrderByUpcomingDate_SameDay_OrdersByHighestPriority()
        {
            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(AppointmentInDays("Same day low", days: 2, priority: 1));
            await services.Tasks.AddAsync(AppointmentInDays("Same day high", days: 2, priority: 5));

            Assert.Equal(["Same day high", "Same day low"], Names(services.Tasks.GetTasks(orderByUpcomingDate: true)));
        }

        [Fact]
        public async Task GetTasks_AnyOrder_LeavesTheCacheOrderAlone()
        {
            TaskModel done = TestData.Task("Done high", priority: 5);

            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(done);
            await services.Tasks.AddAsync(TestData.Task("Pending low", priority: 1));
            await services.Tasks.SetCompletionAsync(done.Id, true);

            _ = services.Tasks.GetTasks(pendingFirst: true).ToList();

            Assert.Equal(["Done high", "Pending low"], Names(services.Tasks.Tasks));
        }

        [Fact]
        public async Task AddAsync_AnyOrder_KeepsTheCacheOrderedByHighestPriority()
        {
            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(TestData.Task("Low", priority: 1));
            await services.Tasks.AddAsync(TestData.Task("High", priority: 5));
            await services.Tasks.AddAsync(TestData.Task("Medium", priority: 3));

            Assert.Equal(["High", "Medium", "Low"], Names(services.Tasks.Tasks));
        }

        [Fact]
        public async Task AddAsync_SamePriority_GoesAfterTheOnesAlreadyThere()
        {
            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(TestData.Task("First", priority: 3));
            await services.Tasks.AddAsync(TestData.Task("Second", priority: 3));
            await services.Tasks.AddAsync(TestData.Task("Third", priority: 3));

            Assert.Equal(["First", "Second", "Third"], Names(services.Tasks.Tasks));
        }

        [Fact]
        public async Task InitializeAsync_StoredTasks_LoadsThemOrderedByHighestPriority()
        {
            using (TestServices services = await StartServicesAsync())
            {
                await services.Tasks.AddAsync(TestData.Task("Low", priority: 1));
                await services.Tasks.AddAsync(TestData.Task("High", priority: 5));
                await services.Tasks.AddAsync(TestData.Task("Medium", priority: 3));
            }

            using TestServices restarted = await StartServicesAsync();

            Assert.Equal(["High", "Medium", "Low"], Names(restarted.Tasks.Tasks));
        }

        [Fact]
        public async Task OrganizeByPending_MixedTasks_MovesCompletedToTheEndOfTheCache()
        {
            TaskModel doneHigh = TestData.Task("Done high", priority: 5);
            TaskModel pendingLow = TestData.Task("Pending low", priority: 1);
            TaskModel pendingMedium = TestData.Task("Pending medium", priority: 3);

            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(doneHigh);
            await services.Tasks.AddAsync(pendingLow);
            await services.Tasks.AddAsync(pendingMedium);
            await services.Tasks.SetCompletionAsync(doneHigh.Id, true);

            services.Tasks.OrganizeByPending();

            //The same instances, moved: nothing is replaced or dropped
            Assert.Equal([pendingMedium, pendingLow, doneHigh], services.Tasks.Tasks);
        }

        [Fact]
        public async Task OrganizeByPriority_AfterOrganizeByPending_RestoresThePriorityOrder()
        {
            TaskModel doneHigh = TestData.Task("Done high", priority: 5);

            using TestServices services = await StartServicesAsync();
            await services.Tasks.AddAsync(doneHigh);
            await services.Tasks.AddAsync(TestData.Task("Pending low", priority: 1));
            await services.Tasks.AddAsync(TestData.Task("Pending medium", priority: 3));
            await services.Tasks.SetCompletionAsync(doneHigh.Id, true);
            services.Tasks.OrganizeByPending();

            services.Tasks.OrganizeByPriority();

            Assert.Equal(["Done high", "Pending medium", "Pending low"], Names(services.Tasks.Tasks));
        }

        [Fact]
        public async Task Organize_EmptyCache_DoesNothing()
        {
            using TestServices services = await StartServicesAsync();

            services.Tasks.OrganizeByPriority();
            services.Tasks.OrganizeByPending();

            Assert.Empty(services.Tasks.Tasks);
        }
    }
}
