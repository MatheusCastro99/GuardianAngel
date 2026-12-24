using GuardianAngel.Core.Models.Baby;
using GuardianAngel.Core.Models.TaskList;
using GuardianAngel.Core.Models.Vaccine;
using GuardianAngel.Core.Persistence;
using GuardianAngel.Core.Services.Vaccine;
using GuardianAngel.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GuardianAngel.Tests.Services
{
    //The schema is built and upgraded by EF Core migrations (ADR-002). These tests sit at the Services root because they cover
    //every feature's tables. A failure here after a model change usually means the migration for it was not generated.
    public class MigrationTests : DatabaseTest
    {
        private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(10);

        [Fact]
        public async Task FirstServiceCall_OnEmptyDatabase_AppliesEveryMigration()
        {
            CancellationToken ct = TestContext.Current.CancellationToken;

            using TestServices services = await StartServicesAsync();

            await using TrackerContext db = await Database.ContextFactory.CreateDbContextAsync(ct);

            string[] allMigrations = db.Database.GetMigrations().ToArray();
            Assert.Contains(allMigrations, x => x.EndsWith("_InitialCreate"));
            Assert.Equal(allMigrations, await db.Database.GetAppliedMigrationsAsync(ct));
            Assert.Empty(await db.Database.GetPendingMigrationsAsync(ct));
        }

        [Fact]
        public async Task Model_MatchesTheMigrationSnapshot()
        {
            CancellationToken ct = TestContext.Current.CancellationToken;

            await using TrackerContext db = await Database.ContextFactory.CreateDbContextAsync(ct);

            //True means TrackerContext or a persisted model changed with no migration generated for it
            Assert.False(db.Database.HasPendingModelChanges());
        }

        [Fact]
        public async Task Migrate_FromInitialCreate_KeepsExistingRows()
        {
            CancellationToken ct = TestContext.Current.CancellationToken;

            Guid babyId = Guid.NewGuid();
            Guid taskId = Guid.NewGuid();
            Guid appointmentId = Guid.NewGuid();
            Guid recordId = Guid.NewGuid();
            Guid vaccineId = new VaccineCatalog().Vaccines[0].Id; //A real catalog id, since records point at it

            await using (TrackerContext db = await Database.ContextFactory.CreateDbContextAsync(ct))
            {
                //Bring the database to the first schema, the way an install of the first release would have it
                string initialCreate = db.Database.GetMigrations().First();
                await db.GetService<IMigrator>().MigrateAsync(initialCreate, cancellationToken: ct);

                //Raw SQL, so the rows don't depend on the current model: this is data written by an older build
                await db.Database.ExecuteSqlAsync($"""
                    INSERT INTO BabyProfiles (Id, Name, DateOfBirth, WeightInLbs, HeightInFt, LastFeed, LastSleep)
                    VALUES ({babyId}, 'Olivia', '2026-08-01 00:00:00', 12.5, 2.1, '2026-11-01 08:00:00', '2026-11-01 07:00:00')
                    """, ct);
                await db.Database.ExecuteSqlAsync($"""
                    INSERT INTO Tasks (Id, AssociatedBabyId, TaskPriority, TaskName, TaskDescription, IsCompleted, TaskType)
                    VALUES ({taskId}, {babyId}, 2, 'Buy crib', 'Check the safety rating', 1, 'Task')
                    """, ct);
                //An appointment is a Tasks row with the discriminator and the four appointment columns filled in
                await db.Database.ExecuteSqlAsync($"""
                    INSERT INTO Tasks (Id, AssociatedBabyId, TaskPriority, TaskName, TaskDescription, IsCompleted, TaskType,
                                       AppointmentLocation, AppointmentDate, AppointmentStartTime, AppointmentEndTime)
                    VALUES ({appointmentId}, {babyId}, 1, 'Checkup', 'Two-month visit', 0, 'Appointment',
                            'City Clinic', '2026-12-01 00:00:00', '09:30:00', '10:00:00')
                    """, ct);
                await db.Database.ExecuteSqlAsync($"""
                    INSERT INTO VaccinationRecords (Id, BabyId, VaccineId, TotalDoses, CompletedDoses, LastAdministered, NextDose)
                    VALUES ({recordId}, {babyId}, {vaccineId}, 3, 1, '2026-10-01 00:00:00', '2026-12-01 00:00:00')
                    """, ct);
            }

            //The app's first call migrates to the latest schema. Every later migration has to carry these rows over, including
            //one that rebuilds a table other rows point at.
            using TestServices services = await StartServicesAsync();

            BabyModel baby = Assert.Single(services.BabyProfiles.BabyProfiles);
            Assert.Equal(babyId, baby.Id);
            Assert.Equal("Olivia", baby.Name);
            Assert.Equal(12.5, baby.WeightInLbs);
            Assert.Equal(2.1, baby.HeightInFt);
            Assert.Equal(new DateTime(2026, 11, 1, 8, 0, 0), baby.LastFeed);
            Assert.Equal(new DateTime(2026, 11, 1, 7, 0, 0), baby.LastSleep);
            Assert.False(baby.IsExpected);
            Assert.Equal(BabySex.Unknown, baby.Sex);

            TaskModel task = Assert.Single(services.Tasks.Tasks, x => x is not AppointmentModel);
            Assert.Equal(taskId, task.Id);
            Assert.Equal(babyId, task.AssociatedBabyId);
            Assert.Equal("Buy crib", task.TaskName);
            Assert.True(task.IsCompleted);

            AppointmentModel appointment = Assert.Single(services.Tasks.GetAppointments());
            Assert.Equal(appointmentId, appointment.Id);
            Assert.Equal(babyId, appointment.AssociatedBabyId);
            Assert.Equal("Checkup", appointment.TaskName);
            Assert.Equal("City Clinic", appointment.AppointmentLocation);
            Assert.Equal(new DateTime(2026, 12, 1), appointment.AppointmentDate);
            Assert.Equal(new TimeSpan(9, 30, 0), appointment.AppointmentStartTime);
            Assert.Equal(new TimeSpan(10, 0, 0), appointment.AppointmentEndTime);

            VaccinationRecordModel record = Assert.Single(services.Vaccines.GetRecordsForBaby(babyId));
            Assert.Equal(recordId, record.Id);
            Assert.Equal(vaccineId, record.VaccineId);
            Assert.Equal(3, record.TotalDoses);
            Assert.Equal(1, record.CompletedDoses);
            Assert.Equal(new DateTime(2026, 10, 1), record.LastAdministered);
            Assert.Equal(new DateTime(2026, 12, 1), record.NextDose);
        }

        [Fact]
        public async Task Migrate_AlreadyUpToDate_ChangesNothing()
        {
            CancellationToken ct = TestContext.Current.CancellationToken;

            BabyModel baby = TestData.Baby();

            using (TestServices services = await StartServicesAsync())
            {
                await services.BabyProfiles.AddAsync(baby);
            }

            await using (TrackerContext db = await Database.ContextFactory.CreateDbContextAsync(ct))
            {
                await db.Database.MigrateAsync(ct);

                Assert.Empty(await db.Database.GetPendingMigrationsAsync(ct));
            }

            using TestServices restarted = await StartServicesAsync();

            Assert.Equal(baby.Id, Assert.Single(restarted.BabyProfiles.BabyProfiles).Id);
        }

        [Fact]
        public async Task Startup_WithAbandonedMigrationLock_OnUpToDateDatabase_Finishes()
        {
            CancellationToken ct = TestContext.Current.CancellationToken;

            BabyModel baby = TestData.Baby();

            using (TestServices services = await StartServicesAsync())
            {
                await services.BabyProfiles.AddAsync(baby);
            }

            await AbandonMigrationLockAsync(ct);

            //The timeout makes a regression fail instead of hanging: EF Core waits for the lock with no timeout of its own
            using TestServices restarted = await StartServicesAsync().WaitAsync(StartupTimeout, ct);

            Assert.Equal(baby.Id, Assert.Single(restarted.BabyProfiles.BabyProfiles).Id);
        }

        [Fact]
        public async Task Startup_WithAbandonedMigrationLock_AndPendingMigrations_AppliesThem()
        {
            CancellationToken ct = TestContext.Current.CancellationToken;

            //A database with no migration applied, so every one is pending
            await AbandonMigrationLockAsync(ct);

            using TestServices services = await StartServicesAsync().WaitAsync(StartupTimeout, ct);

            await using TrackerContext db = await Database.ContextFactory.CreateDbContextAsync(ct);

            Assert.Empty(await db.Database.GetPendingMigrationsAsync(ct));
        }

        //Takes EF Core's own migration lock and never releases it, which is what a process killed during a migration leaves behind
        private async Task AbandonMigrationLockAsync(CancellationToken ct)
        {
            await using TrackerContext db = await Database.ContextFactory.CreateDbContextAsync(ct);

            await db.GetService<IHistoryRepository>().AcquireDatabaseLockAsync(ct);
        }
    }
}
