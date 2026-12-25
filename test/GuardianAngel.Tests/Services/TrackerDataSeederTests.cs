#if DEBUG
using GuardianAngel.Core.Models.Baby;
using GuardianAngel.Core.Models.Vaccine;
using GuardianAngel.Core.Services;
using GuardianAngel.Core.Services.Vaccine;
using GuardianAngel.Tests.Infrastructure;

namespace GuardianAngel.Tests.Services
{
    //The sample babies and vaccination records of the throwaway-data build (#236). The seeder method exists only in Debug.
    public class TrackerDataSeederTests : DatabaseTest
    {
        private readonly VaccineCatalog _catalog = new();

        private Task SeedAsync(TestServices services) =>
            TrackerDataSeeder.SeedSampleBabiesIfEmptyAsync(services.BabyProfiles, services.Vaccines, _catalog);

        private static BabyModel Baby(TestServices services, string name) =>
            Assert.Single(services.BabyProfiles.BabyProfiles, x => x.Name == name);

        private VaccinationRecordModel Record(TestServices services, BabyModel baby, string vaccineName) =>
            Assert.Single(services.Vaccines.GetRecordsForBaby(baby.Id), x => _catalog.GetById(x.VaccineId)!.Name == vaccineName);

        [Fact]
        public async Task SeedSampleBabies_EmptyCache_AddsOneBabyOfEachKind()
        {
            using TestServices services = await StartServicesAsync();

            await SeedAsync(services);

            Assert.Equal(3, services.BabyProfiles.BabyProfiles.Count);

            BabyModel olivia = Baby(services, "Olivia");
            Assert.True(olivia.IsBorn);
            Assert.Equal(BabySex.Girl, olivia.Sex);
            Assert.Equal(DateTime.Today.AddMonths(-4), olivia.DateOfBirth);
            Assert.NotEqual(0, olivia.WeightInLbs);
            Assert.NotEqual(0, olivia.HeightInFt);
            Assert.Equal(DateTime.Today, olivia.LastFeed!.Value.Date);
            Assert.Equal(DateTime.Today, olivia.LastSleep!.Value.Date);
            Assert.True(olivia.LastFeed <= DateTime.Now);
            Assert.True(olivia.LastSleep <= DateTime.Now);

            BabyModel noah = Baby(services, "Noah");
            Assert.True(noah.IsBorn);
            Assert.Equal(BabySex.Boy, noah.Sex);
            Assert.Equal(DateTime.Today.AddMonths(-14), noah.DateOfBirth);
            Assert.Equal(0, noah.WeightInLbs);
            Assert.Equal(0, noah.HeightInFt);
            Assert.Null(noah.LastFeed);
            Assert.Null(noah.LastSleep);

            BabyModel expected = Baby(services, "Baby Castle");
            Assert.True(expected.IsExpected);
            Assert.Equal(BabySex.Unknown, expected.Sex);
            Assert.Equal(DateTime.Today.AddMonths(2), expected.DateOfBirth);
            Assert.Empty(services.Vaccines.GetRecordsForBaby(expected.Id));
        }

        [Fact]
        public async Task SeedSampleBabies_EmptyCache_AddsRecordsInEachState()
        {
            using TestServices services = await StartServicesAsync();

            await SeedAsync(services);

            BabyModel olivia = Baby(services, "Olivia");
            Assert.Equal(4, services.Vaccines.GetRecordsForBaby(olivia.Id).Count);
            Assert.True(Record(services, olivia, "DTaP").IsOverdue);
            Assert.True(Record(services, olivia, "Polio (IPV)").IsDueToday);
            Assert.True(Record(services, olivia, "Pneumococcal (PCV)").IsDueSoon);

            VaccinationRecordModel rotavirus = Record(services, olivia, "Rotavirus");
            Assert.False(rotavirus.IsCompleted);
            Assert.True(rotavirus.NextDose > DateTime.Today.AddDays(VaccinationRecordModel.DueSoonWindowDays));

            BabyModel noah = Baby(services, "Noah");
            Assert.Equal(3, services.Vaccines.GetRecordsForBaby(noah.Id).Count);
            Assert.True(Record(services, noah, "Hepatitis B").IsCompleted);

            VaccinationRecordModel mmr = Record(services, noah, "MMR");
            Assert.False(mmr.IsCompleted);
            Assert.Null(mmr.NextDose);

            VaccinationRecordModel flu = Record(services, noah, "Flu (Influenza)");
            Assert.Null(flu.TotalDoses);
            Assert.True(flu.IsCurrent);

            //What the add vaccine form accepts: up to 10 total doses, no more given than the total, and no dose from the future
            Assert.All(services.Vaccines.VaccinationRecords, record =>
            {
                Assert.InRange(record.CompletedDoses, 1, record.TotalDoses ?? 30);
                Assert.True(record.TotalDoses is null or <= 10);
                Assert.True(record.LastAdministered <= DateTime.Today);
            });
        }

        [Fact]
        public async Task SeedSampleBabies_RunTwice_AddsNothingTheSecondTime()
        {
            using TestServices services = await StartServicesAsync();
            await SeedAsync(services);

            await SeedAsync(services);

            Assert.Equal(3, services.BabyProfiles.BabyProfiles.Count);
            Assert.Equal(7, services.Vaccines.VaccinationRecords.Count);
        }

        [Fact]
        public async Task SeedSampleBabies_ABabyIsAlreadyStored_AddsNothing()
        {
            using TestServices services = await StartServicesAsync();
            BabyModel stored = TestData.Baby("Sam");
            await services.BabyProfiles.AddAsync(stored);

            await SeedAsync(services);

            Assert.Same(stored, Assert.Single(services.BabyProfiles.BabyProfiles));
            Assert.Empty(services.Vaccines.VaccinationRecords);
        }

        [Fact]
        public async Task SeedSampleBabies_AfterARestart_KeepsTheDataAndAddsNoDuplicates()
        {
            using (TestServices services = await StartServicesAsync())
            {
                await SeedAsync(services);
            }

            using TestServices restarted = await StartServicesAsync();
            await SeedAsync(restarted);

            Assert.Equal(3, restarted.BabyProfiles.BabyProfiles.Count);
            Assert.Equal(7, restarted.Vaccines.VaccinationRecords.Count);
            Assert.True(Record(restarted, Baby(restarted, "Olivia"), "DTaP").IsOverdue);
            Assert.True(Baby(restarted, "Baby Castle").IsExpected);
        }
    }
}
#endif
