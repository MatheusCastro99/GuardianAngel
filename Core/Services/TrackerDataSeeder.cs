using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Interfaces.TaskList;
using GuardianAngel.Core.Interfaces.Vaccine;
using GuardianAngel.Core.Models.Baby;
using GuardianAngel.Core.Models.TaskList;
using GuardianAngel.Core.Models.Vaccine;

namespace GuardianAngel.Core.Services
{
    //Seeds mock data for development (ADR-009). Debug builds only, and each kind only when its loaded cache is empty, so relaunching
    //never duplicates it. Writes go through the cache services (ADR-001), exercising the full cache -> database path.
    //Sample tasks go into every Debug build; sample babies and vaccination records only into the throwaway-data build (#236).
    //Must run after the services' InitializeAsync, and callers must not run it concurrently; App's single startup run guarantees both.
    public static class TrackerDataSeeder
    {
        public static async Task SeedIfEmptyAsync(ITaskListService taskListService)
        {
#if DEBUG
            if (taskListService.Tasks.Count > 0)
            {
                return;
            }

            foreach (TaskModel mockTask in CreateMockTasks())
            {
                await taskListService.AddAsync(mockTask);
            }
#else
            await Task.CompletedTask;
#endif
        }

#if DEBUG
        //One baby of each kind the screens tell apart, with vaccination records in each state they show. Dates count from today,
        //on the first start, so the states drift as days go by until the data is deleted.
        public static async Task SeedSampleBabiesIfEmptyAsync(IBabyProfileService babyProfileService, IVaccineService vaccineService,
            IVaccineCatalog vaccineCatalog)
        {
            if (babyProfileService.BabyProfiles.Count > 0)
            {
                return;
            }

            DateTime today = DateTime.Today;
            DateTime now = DateTime.Now;

            //Born, with everything measured and logged
            var olivia = new BabyModel
            {
                Name = "Olivia",
                DateOfBirth = today.AddMonths(-4),
                Sex = BabySex.Girl,
                WeightInLbs = 14.2,
                HeightInFt = 2.05,
                LastFeed = EarlierToday(now, 1),
                LastSleep = EarlierToday(now, 2)
            };

            //Born, with nothing measured or logged
            var noah = new BabyModel { Name = "Noah", DateOfBirth = today.AddMonths(-14), Sex = BabySex.Boy };

            var expected = new BabyModel { Name = "Baby Castle", DateOfBirth = today.AddMonths(2), IsExpected = true };

            foreach (BabyModel baby in new[] { olivia, noah, expected })
            {
                await babyProfileService.AddAsync(baby);
            }

            //The catalog is looked up by CVX code; its names are wording and may change
            List<VaccineModel> catalog = vaccineCatalog.Vaccines.Concat(vaccineCatalog.RecurrentVaccines).ToList();

            VaccinationRecordModel Record(BabyModel baby, string cvxCode, int? totalDoses, int completedDoses,
                DateTime lastAdministered, DateTime? nextDose = null) => new()
                {
                    BabyId = baby.Id,
                    VaccineId = catalog.Single(x => x.CvxCode == cvxCode).Id,
                    TotalDoses = totalDoses,
                    CompletedDoses = completedDoses,
                    LastAdministered = lastAdministered,
                    NextDose = nextDose
                };

            VaccinationRecordModel[] records =
            [
                Record(olivia, "107", 5, 1, today.AddMonths(-2), today.AddDays(-7)), //DTaP: overdue
                Record(olivia, "89", 4, 1, today.AddMonths(-2), today), //Polio: due today
                Record(olivia, "152", 4, 1, today.AddMonths(-2), today.AddDays(7)), //Pneumococcal: due soon
                Record(olivia, "122", 3, 2, today.AddDays(-30), today.AddDays(30)), //Rotavirus: next dose past the due-soon window
                Record(noah, "45", 3, 3, today.AddMonths(-8)), //Hepatitis B: complete
                Record(noah, "03", 2, 1, today.AddMonths(-2)), //MMR: no next dose set
                Record(noah, "88", null, 1, today.AddMonths(-3)) //Flu: seasonal and current
            ];

            foreach (VaccinationRecordModel record in records)
            {
                await vaccineService.AddAsync(record);
            }
        }

        //Some hours back, but never before today
        private static DateTime EarlierToday(DateTime now, int hours)
        {
            DateTime earlier = now.AddHours(-hours);
            return earlier < now.Date ? now.Date : earlier;
        }

        private static IEnumerable<TaskModel> CreateMockTasks()
        {
            yield return new TaskModel(5, "Organize Room", "Make Space for the baby!");
            yield return new TaskModel(10, "Prepare for baby", "Baby about to go Hello World!");
            yield return new AppointmentModel("NJ", new(2026, 09, 15, 0, 0, 0, DateTimeKind.Local), new(23, 0, 0), new(23, 30, 0), 7, "BabyShower", "Get gifts");
            yield return new AppointmentModel("Hospital", new(2026, 09, 25, 0, 0, 0, DateTimeKind.Local), new(09, 15, 0), new(10, 0, 0), 8, "Imaging", "See the baby!");
            yield return new AppointmentModel("Home", new(2026, 08, 25, 0, 0, 0, DateTimeKind.Local), new(09, 15, 0), new(10, 0, 0), 8, "Talk to Baby", "Getting the little one used to my voice");
            yield return new AppointmentModel("In my pc", new(2026, 08, 26, 0, 0, 0, DateTimeKind.Local), new(10, 0, 0), new(11, 0, 0), 8, "Finish app", "BUGS...BUGS EVERYWHERE (Not really)");
            yield return new AppointmentModel("Bed", new(2026, 08, 24, 0, 0, 0, DateTimeKind.Local), new(20, 0, 0), new(21, 30, 0), 8, "Sleep", "Or try to");
        }
#endif
    }
}
