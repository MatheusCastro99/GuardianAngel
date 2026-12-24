using GuardianAngel.Core.Collections;
using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Interfaces;
using GuardianAngel.Core.Models.Baby;
using System.Collections.ObjectModel;

namespace GuardianAngel.Core.Services.Baby
{
    //In-memory cache of baby profiles. Writes persist through ITrackerDbService first; the collection only changes once the
    //database has committed, so a failed save (DbCommunicationException) leaves it untouched. Entries are found again by Id after the await (ADR-007).
    public class BabyProfileService : IBabyProfileService
    {
        private readonly ITrackerDbService _trackerDbService;
        private Task? _initializationTask;
        private readonly RangeObservableCollection<BabyModel> _babyProfiles = new();
        public ObservableCollection<BabyModel> BabyProfiles => _babyProfiles;

        public BabyProfileService(ITrackerDbService trackerDbService)
        {
            _trackerDbService = trackerDbService;
        }

        //Loads the cache from the database once at startup. Concurrent callers share the same load, so a re-created window
        //can't duplicate entries; a failed load is retried on the next call instead of leaving the cache empty for the session.
        public Task InitializeAsync()
        {
            if (_initializationTask is null || _initializationTask.IsFaulted || _initializationTask.IsCanceled)
            {
                _initializationTask = LoadBabyProfilesAsync();
            }

            return _initializationTask;
        }

        //One Reset for the whole load. TaskListService treats a Reset as "clear links to missing babies"; that is harmless here
        //because profiles load before tasks (see App.RunStartupAsync), so the task list is still empty.
        private async Task LoadBabyProfilesAsync()
        {
            _babyProfiles.AddRange(await _trackerDbService.GetBabyProfilesAsync());
        }

        public async Task AddAsync(BabyModel babyProfile)
        {
            ClearUnbornDetails(babyProfile);
            RoundMeasurements(babyProfile);
            babyProfile.WeightUpdatedOn = StampMeasurement(babyProfile.WeightInLbs, 0, null);
            babyProfile.HeightUpdatedOn = StampMeasurement(babyProfile.HeightInFt, 0, null);

            await _trackerDbService.AddBabyProfileAsync(babyProfile);
            BabyProfiles.Add(babyProfile);
        }

        //The database clears this baby from its tasks first (ON DELETE SET NULL). Removing the profile from the cache afterwards
        //raises CollectionChanged, and TaskListService mirrors that by clearing the same links in memory.
        public async Task RemoveAsync(Guid babyId)
        {
            if (!BabyProfiles.Any(x => x.Id == babyId))
                return;

            await _trackerDbService.RemoveBabyProfileAsync(babyId);

            var removedProfile = BabyProfiles.FirstOrDefault(x => x.Id == babyId);

            if (removedProfile is not null)
            {
                BabyProfiles.Remove(removedProfile);
            }
        }

        public async Task UpdateAsync(BabyModel babyProfile)
        {
            var storedProfile = BabyProfiles.FirstOrDefault(x => x.Id == babyProfile.Id);

            if (storedProfile is null)
                return;

            //The dates are worked out here, against what is stored, so whatever dates the caller passed are ignored
            ClearUnbornDetails(babyProfile);
            RoundMeasurements(babyProfile);
            babyProfile.WeightUpdatedOn = StampMeasurement(babyProfile.WeightInLbs, storedProfile.WeightInLbs, storedProfile.WeightUpdatedOn);
            babyProfile.HeightUpdatedOn = StampMeasurement(babyProfile.HeightInFt, storedProfile.HeightInFt, storedProfile.HeightUpdatedOn);

            await _trackerDbService.UpdateBabyProfileAsync(babyProfile);

            var existingProfile = BabyProfiles.FirstOrDefault(x => x.Id == babyProfile.Id);

            if (existingProfile is not null)
            {
                BabyProfiles[BabyProfiles.IndexOf(existingProfile)] = babyProfile;
            }
        }

        //An expected baby has nothing to measure or log yet
        private static void ClearUnbornDetails(BabyModel babyProfile)
        {
            if (!babyProfile.IsExpected)
                return;

            babyProfile.WeightInLbs = 0;
            babyProfile.HeightInFt = 0;
            babyProfile.LastFeed = null;
            babyProfile.LastSleep = null;
        }

        //Two decimals is what AddBabyPage shows when a profile is edited. Storing the same precision means saving an untouched
        //profile writes the same numbers back, so it never counts as a change.
        private static void RoundMeasurements(BabyModel babyProfile)
        {
            babyProfile.WeightInLbs = Math.Round(babyProfile.WeightInLbs, 2, MidpointRounding.AwayFromZero);
            babyProfile.HeightInFt = Math.Round(babyProfile.HeightInFt, 2, MidpointRounding.AwayFromZero);
        }

        //0 means not measured, so it has no date. A changed value is dated today; an unchanged one keeps the date it had.
        private static DateTime? StampMeasurement(double value, double storedValue, DateTime? storedDate)
        {
            if (value == 0)
                return null;

            return value == storedValue ? storedDate : DateTime.Today;
        }
    }
}
