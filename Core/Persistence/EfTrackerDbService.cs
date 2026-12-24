using GuardianAngel.Core.Exceptions;
using GuardianAngel.Core.Interfaces;
using GuardianAngel.Core.Models.Baby;
using GuardianAngel.Core.Models.TaskList;
using GuardianAngel.Core.Models.Vaccine;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace GuardianAngel.Core.Persistence
{
    //EF Core SQLite implementation of the persistence boundary. Every call uses its own short-lived context.
    //Every public method runs through ExecuteReadAsync or ExecuteWriteAsync, which turn database failures into DbCommunicationException.
    public class EfTrackerDbService : ITrackerDbService
    {
#if DEBUG
        private enum SimulatedDbFailure { None, Load, Save }

        //Set to true for one run to start from an empty database: it is deleted, then migrated. Migrations upgrade a database in place,
        //so this is only for a database no migration can upgrade (one built before migrations existed has no migration history).
        //Set it back afterwards, or every launch starts from an empty database. static readonly rather than const, so the compiler doesn't flag dead code.
        private static readonly bool ResetDatabaseOnStartup = false;

        //Set for a run to exercise the failure handling. Load fails every read (the startup load), Save fails every write.
        //The call throws before it reaches the database, so no stored data is touched. Set it back to None afterwards.
        //Use breakpoint + Watch window to change it at runtime, so the same run can exercise both failure types.
        private static SimulatedDbFailure SimulateDbFailure = SimulatedDbFailure.None;
#endif

        private readonly IDbContextFactory<TrackerContext> _contextFactory;
        private Task? _databaseReadyTask;

        public EfTrackerDbService(IDbContextFactory<TrackerContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public Task<IReadOnlyList<TaskModel>> GetTasksAsync() =>
            ExecuteReadAsync<IReadOnlyList<TaskModel>>(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                return await db.Tasks.AsNoTracking().ToListAsync();
            });

        public Task AddTaskAsync(TaskModel task) =>
            ExecuteWriteAsync(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                db.Tasks.Add(task);
                await db.SaveChangesAsync();
            });

        //A task <-> appointment conversion changes the row's type, which EF can't do in place. The row is deleted and
        //re-inserted under the same Id, in one transaction so a failure can't lose the record.
        public Task UpdateTaskAsync(TaskModel task) =>
            ExecuteWriteAsync(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                TaskModel? storedTask = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(x => x.Id == task.Id);

                //A missing row goes through Update too: SaveChanges then affects 0 rows and throws DbUpdateConcurrencyException,
                //so the caller gets DbCommunicationException instead of a silent success, and the cache is never updated for a
                //row that wasn't saved. Same behavior as UpdateBabyProfileAsync.
                if (storedTask is null || storedTask.GetType() == task.GetType())
                {
                    db.Tasks.Update(task);
                    await db.SaveChangesAsync();
                    return;
                }

                await using var transaction = await db.Database.BeginTransactionAsync();
                await db.Tasks.Where(x => x.Id == task.Id).ExecuteDeleteAsync();
                db.Tasks.Add(task);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            });

        public Task RemoveTaskAsync(Guid taskId) =>
            ExecuteWriteAsync(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                await db.Tasks.Where(x => x.Id == taskId).ExecuteDeleteAsync();
            });

        public Task<IReadOnlyList<BabyModel>> GetBabyProfilesAsync() =>
            ExecuteReadAsync<IReadOnlyList<BabyModel>>(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                return await db.BabyProfiles.AsNoTracking().ToListAsync();
            });

        public Task AddBabyProfileAsync(BabyModel babyProfile) =>
            ExecuteWriteAsync(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                db.BabyProfiles.Add(babyProfile);
                await db.SaveChangesAsync();
            });

        public Task UpdateBabyProfileAsync(BabyModel babyProfile) =>
            ExecuteWriteAsync(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                db.BabyProfiles.Update(babyProfile);
                await db.SaveChangesAsync();
            });

        //The foreign keys clear this baby from its tasks (ON DELETE SET NULL) and delete its vaccination records (ON DELETE CASCADE)
        //in the same statement
        public Task RemoveBabyProfileAsync(Guid babyId) =>
            ExecuteWriteAsync(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                await db.BabyProfiles.Where(x => x.Id == babyId).ExecuteDeleteAsync();
            });

        public Task<IReadOnlyList<VaccinationRecordModel>> GetVaccinationRecordsAsync() =>
            ExecuteReadAsync<IReadOnlyList<VaccinationRecordModel>>(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                return await db.VaccinationRecords.AsNoTracking().ToListAsync();
            });

        //A duplicate baby + vaccine pair fails the unique index, so the caller gets DbCommunicationException
        public Task AddVaccinationRecordAsync(VaccinationRecordModel record) =>
            ExecuteWriteAsync(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                db.VaccinationRecords.Add(record);
                await db.SaveChangesAsync();
            });

        //A missing row throws DbUpdateConcurrencyException, same as UpdateBabyProfileAsync
        public Task UpdateVaccinationRecordAsync(VaccinationRecordModel record) =>
            ExecuteWriteAsync(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                db.VaccinationRecords.Update(record);
                await db.SaveChangesAsync();
            });

        public Task RemoveVaccinationRecordAsync(Guid recordId) =>
            ExecuteWriteAsync(async () =>
            {
                await using TrackerContext db = await CreateContextAsync();
                await db.VaccinationRecords.Where(x => x.Id == recordId).ExecuteDeleteAsync();
            });

        //Context creation runs inside the wrapped operation, so a database that can't be created or opened surfaces the same way.
        private static async Task<T> ExecuteReadAsync<T>(Func<Task<T>> operation, [CallerMemberName] string operationName = "")
        {
#if DEBUG
            ThrowIfSimulated(SimulatedDbFailure.Load, operationName);
#endif
            try
            {
                return await operation();
            }
            catch (Exception ex) when (IsDatabaseFailure(ex))
            {
                throw Wrap(ex, operationName);
            }
        }

        private static async Task ExecuteWriteAsync(Func<Task> operation, [CallerMemberName] string operationName = "")
        {
#if DEBUG
            ThrowIfSimulated(SimulatedDbFailure.Save, operationName);
#endif
            try
            {
                await operation();
            }
            catch (Exception ex) when (IsDatabaseFailure(ex))
            {
                throw Wrap(ex, operationName);
            }
        }

        //SqliteException derives from DbException. Anything else is a programming error and is left to surface as-is.
        private static bool IsDatabaseFailure(Exception ex) => ex is DbUpdateException or DbException;

        //A model-vs-schema bug (e.g. a NULL written into a NOT NULL column) is also a DbUpdateException, so the user sees a failed
        //save. The full inner exception goes to Debug output so the real cause stays visible while developing.
        private static DbCommunicationException Wrap(Exception ex, string operationName)
        {
            Debug.WriteLine($"Database failure in {operationName}: {ex}");
            return new DbCommunicationException($"Database communication failed during {operationName}.", ex);
        }

#if DEBUG
        private static void ThrowIfSimulated(SimulatedDbFailure failure, string operationName)
        {
            //failure is the SimulatedDbFailure state passed as argument when method is called.
            //SimulateDbFailure is the current state of the static field, which the method uses to test against failure.
            //For forced failures only. SimulateDbFailure controls the behavior of this method
            if (SimulateDbFailure != failure)
                return;

            Debug.WriteLine($"Simulated {failure} failure in {operationName}. Set SimulateDbFailure back to None afterwards.");
            throw new DbCommunicationException($"Simulated {failure} failure during {operationName}.");
        }
#endif

        private async Task<TrackerContext> CreateContextAsync()
        {
            await EnsureDatabaseReadyAsync();
            return await _contextFactory.CreateDbContextAsync();
        }

        //Creates and migrates the database on first use. Concurrent callers share the same run; a failed run is retried on the next call.
        private Task EnsureDatabaseReadyAsync()
        {
            if (_databaseReadyTask is null || _databaseReadyTask.IsFaulted || _databaseReadyTask.IsCanceled)
            {
                _databaseReadyTask = CreateDatabaseAsync();
            }

            return _databaseReadyTask;
        }

        private async Task CreateDatabaseAsync()
        {
            await using TrackerContext db = await _contextFactory.CreateDbContextAsync();

#if DEBUG
            if (ResetDatabaseOnStartup)
            {
                await db.Database.EnsureDeletedAsync();
                Debug.WriteLine("Database reset: ResetDatabaseOnStartup is on. Turn it off after this run.");
            }
#endif

            //Nothing to apply: return before MigrateAsync, which takes EF Core's migration lock on every call
            if (!(await db.Database.GetPendingMigrationsAsync()).Any())
                return;

            //The SQLite migration lock is a table row that EF Core polls for with no timeout, so a row left by a killed process would
            //block this launch and every later one. The table is dropped, and MigrateAsync recreates it. A database that doesn't exist
            //yet has no lock to clear, and MigrateAsync has to be the one that creates the file.
            //A table rebuild commits in steps too: EF Core copies the rows into ef_temp_<table>, then replaces the original with it.
            //A process killed between those commits leaves the copy behind, and the rebuild then fails on every launch because the
            //table already exists. The original is still in place at that point, so the copy is dropped and the rebuild starts over.
            //A migration that rebuilds another table needs its own line here.
            if (await db.Database.CanConnectAsync())
            {
                await db.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS \"__EFMigrationsLock\"");
                await db.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS \"ef_temp_BabyProfiles\"");
            }

            //Creates the database and applies every migration not yet applied. Never call this inside an explicit transaction.
            await db.Database.MigrateAsync();
            Debug.WriteLine($"Database migrated: {db.Database.GetDbConnection().DataSource}");
        }
    }
}
