using GuardianAngel.Core.Models.Baby;
using GuardianAngel.Core.Models.TaskList;
using GuardianAngel.Core.Models.Vaccine;
using GuardianAngel.Core.Persistence;
using GuardianAngel.Core.Services.Vaccine;
using GuardianAngel.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Data.Common;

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

            RowIds ids = RowIds.New();
            await InsertRowsAtInitialCreateAsync(Database, ids, ct);

            //The app's first call migrates to the latest schema. Every later migration has to carry these rows over, including
            //one that rebuilds a table other rows point at.
            using TestServices services = await StartServicesAsync();

            AssertRowsKept(services, ids);
        }

        //A process killed during the upgrade leaves it half done: a table rebuild commits in steps, and the history row comes last.
        //The next launch has to finish it, wherever it stopped.
        [Fact]
        public async Task Migrate_StoppedBeforeAnyStatement_CompletesAtTheNextStart()
        {
            CancellationToken ct = TestContext.Current.CancellationToken;

            //One full upgrade, to learn which statements it runs
            var fullRun = new ProcessKill(stopAt: int.MaxValue);

            using (var database = new TestDatabase())
            {
                await InsertRowsAtInitialCreateAsync(database, RowIds.New(), ct);
                await StartInterruptibleAsync(database, fullRun);
            }

            //Guards against a test that stops nowhere interesting
            Assert.Contains(fullRun.Statements, x => x.Contains("DROP TABLE \"BabyProfiles\""));

            for (int stopAt = 1; stopAt <= fullRun.Statements.Count; stopAt++)
            {
                using var database = new TestDatabase();
                RowIds ids = RowIds.New();
                await InsertRowsAtInitialCreateAsync(database, ids, ct);

                var kill = new ProcessKill(stopAt);
                await Assert.ThrowsAnyAsync<Exception>(() => StartInterruptibleAsync(database, kill));

                //The restarted app opens a new connection, which has foreign keys on whatever the old one was doing
                await using (TrackerContext db = await database.ContextFactory.CreateDbContextAsync(ct))
                {
                    await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = 1", ct);
                }

                try
                {
                    using TestServices services = await TestServices.StartAsync(database).WaitAsync(StartupTimeout, ct);

                    AssertRowsKept(services, ids);

                    await using TrackerContext db = await database.ContextFactory.CreateDbContextAsync(ct);
                    Assert.Empty(await db.Database.GetPendingMigrationsAsync(ct));
                }
                catch (Exception ex)
                {
                    Assert.Fail($"Stopped before statement {stopAt}, \"{kill.Statements[stopAt - 1]}\": {ex}");
                }
            }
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

        private static async Task InsertRowsAtInitialCreateAsync(TestDatabase database, RowIds ids, CancellationToken ct)
        {
            await using TrackerContext db = await database.ContextFactory.CreateDbContextAsync(ct);

            //Bring the database to the first schema, the way an install of the first release would have it
            string initialCreate = db.Database.GetMigrations().First();
            await db.GetService<IMigrator>().MigrateAsync(initialCreate, cancellationToken: ct);

            //Raw SQL, so the rows don't depend on the current model: this is data written by an older build
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO BabyProfiles (Id, Name, DateOfBirth, WeightInLbs, HeightInFt, LastFeed, LastSleep)
                VALUES ({ids.Baby}, 'Olivia', '2026-08-01 00:00:00', 12.5, 2.1, '2026-11-01 08:00:00', '2026-11-01 07:00:00')
                """, ct);
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO Tasks (Id, AssociatedBabyId, TaskPriority, TaskName, TaskDescription, IsCompleted, TaskType)
                VALUES ({ids.Task}, {ids.Baby}, 2, 'Buy crib', 'Check the safety rating', 1, 'Task')
                """, ct);
            //An appointment is a Tasks row with the discriminator and the four appointment columns filled in
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO Tasks (Id, AssociatedBabyId, TaskPriority, TaskName, TaskDescription, IsCompleted, TaskType,
                                   AppointmentLocation, AppointmentDate, AppointmentStartTime, AppointmentEndTime)
                VALUES ({ids.Appointment}, {ids.Baby}, 1, 'Checkup', 'Two-month visit', 0, 'Appointment',
                        'City Clinic', '2026-12-01 00:00:00', '09:30:00', '10:00:00')
                """, ct);
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO VaccinationRecords (Id, BabyId, VaccineId, TotalDoses, CompletedDoses, LastAdministered, NextDose)
                VALUES ({ids.Record}, {ids.Baby}, {ids.Vaccine}, 3, 1, '2026-10-01 00:00:00', '2026-12-01 00:00:00')
                """, ct);
        }

        private static void AssertRowsKept(TestServices services, RowIds ids)
        {
            BabyModel baby = Assert.Single(services.BabyProfiles.BabyProfiles);
            Assert.Equal(ids.Baby, baby.Id);
            Assert.Equal("Olivia", baby.Name);
            Assert.Equal(12.5, baby.WeightInLbs);
            Assert.Equal(2.1, baby.HeightInFt);
            Assert.Equal(new DateTime(2026, 11, 1, 8, 0, 0), baby.LastFeed);
            Assert.Equal(new DateTime(2026, 11, 1, 7, 0, 0), baby.LastSleep);
            Assert.False(baby.IsExpected);
            Assert.Equal(BabySex.Unknown, baby.Sex);

            TaskModel task = Assert.Single(services.Tasks.Tasks, x => x is not AppointmentModel);
            Assert.Equal(ids.Task, task.Id);
            Assert.Equal(ids.Baby, task.AssociatedBabyId);
            Assert.Equal("Buy crib", task.TaskName);
            Assert.True(task.IsCompleted);

            AppointmentModel appointment = Assert.Single(services.Tasks.GetAppointments());
            Assert.Equal(ids.Appointment, appointment.Id);
            Assert.Equal(ids.Baby, appointment.AssociatedBabyId);
            Assert.Equal("Checkup", appointment.TaskName);
            Assert.Equal("City Clinic", appointment.AppointmentLocation);
            Assert.Equal(new DateTime(2026, 12, 1), appointment.AppointmentDate);
            Assert.Equal(new TimeSpan(9, 30, 0), appointment.AppointmentStartTime);
            Assert.Equal(new TimeSpan(10, 0, 0), appointment.AppointmentEndTime);

            VaccinationRecordModel record = Assert.Single(services.Vaccines.GetRecordsForBaby(ids.Baby));
            Assert.Equal(ids.Record, record.Id);
            Assert.Equal(ids.Vaccine, record.VaccineId);
            Assert.Equal(3, record.TotalDoses);
            Assert.Equal(1, record.CompletedDoses);
            Assert.Equal(new DateTime(2026, 10, 1), record.LastAdministered);
            Assert.Equal(new DateTime(2026, 12, 1), record.NextDose);
        }

        //The app's first database call, on the test database's connection, with every statement passing through the interceptor
        private static async Task StartInterruptibleAsync(TestDatabase database, ProcessKill kill)
        {
            await using TrackerContext db = await database.ContextFactory.CreateDbContextAsync();

            DbContextOptions<TrackerContext> options = new DbContextOptionsBuilder<TrackerContext>()
                .UseSqlite(db.Database.GetDbConnection())
                .AddInterceptors(kill)
                .Options;

            await new EfTrackerDbService(new InterruptibleContextFactory(options)).GetBabyProfilesAsync();
        }

        private sealed record RowIds(Guid Baby, Guid Task, Guid Appointment, Guid Record, Guid Vaccine)
        {
            //The vaccine is a real catalog id, since records point at it
            public static RowIds New() =>
                new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new VaccineCatalog().Vaccines[0].Id);
        }

        private sealed class InterruptibleContextFactory(DbContextOptions<TrackerContext> options) : IDbContextFactory<TrackerContext>
        {
            public TrackerContext CreateDbContext() => new TrackerContext(options);
        }

        //Stands in for the process dying before statement number stopAt: that statement and every later one throws, so nothing
        //after it reaches the database. An open transaction rolls back, as SQLite does for a killed process.
        private sealed class ProcessKill(int stopAt) : DbCommandInterceptor
        {
            public List<string> Statements { get; } = [];

            public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
                InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                Run(command);
                return ValueTask.FromResult(result);
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
                InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                Run(command);
                return ValueTask.FromResult(result);
            }

            public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData,
                InterceptionResult<object> result, CancellationToken cancellationToken = default)
            {
                Run(command);
                return ValueTask.FromResult(result);
            }

            private void Run(DbCommand command)
            {
                Statements.Add(command.CommandText);

                if (Statements.Count >= stopAt)
                    throw new InvalidOperationException($"Process killed before: {command.CommandText}");
            }
        }
    }
}
