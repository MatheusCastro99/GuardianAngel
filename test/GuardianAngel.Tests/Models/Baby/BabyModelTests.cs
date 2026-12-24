using GuardianAngel.Core.Models.Baby;
using System.Globalization;

namespace GuardianAngel.Tests.Models.Baby
{
    public class BabyModelTests
    {
        [Theory]
        [InlineData(10, "Baby due in 10 days")]
        [InlineData(1, "Baby due in 1 day")]
        [InlineData(0, "Baby due today")]
        [InlineData(-1, "Due date was 1 day ago")]
        [InlineData(-3, "Due date was 3 days ago")]
        public void AgeText_ExpectedBaby_CountsFromTheDueDate(int daysFromToday, string expected)
        {
            var baby = new BabyModel { DateOfBirth = DateTime.Today.AddDays(daysFromToday), IsExpected = true };

            Assert.False(baby.IsBorn);
            Assert.Equal(expected, baby.AgeText);
        }

        [Fact]
        public void AgeText_ExpectedBabyMonthsPastTheDueDate_NeverReadsAsAnAge()
        {
            var baby = new BabyModel { DateOfBirth = DateTime.Today.AddMonths(-2), IsExpected = true };

            Assert.Equal("Due date was 2 months ago", baby.AgeText);
        }

        [Fact]
        public void AgeText_BornToday()
        {
            var baby = new BabyModel { DateOfBirth = DateTime.Today };

            Assert.True(baby.IsBorn);
            Assert.Equal("Born today", baby.AgeText);
        }

        [Fact]
        public void AgeText_BornMonthsAgo_IsAnAge()
        {
            var baby = new BabyModel { DateOfBirth = DateTime.Today.AddMonths(-3) };

            Assert.True(baby.IsBorn);
            Assert.Equal("3 months old", baby.AgeText);
        }

        //A row stored before the flag existed: the future date alone says the baby is expected
        [Fact]
        public void AgeText_FutureDateWithoutTheFlag_ReadsAsExpected()
        {
            var baby = new BabyModel { DateOfBirth = DateTime.Today.AddDays(10) };

            Assert.False(baby.IsBorn);
            Assert.Equal("Baby due in 10 days", baby.AgeText);
        }

        [Fact]
        public void MeasurementTexts_NotMeasured_ReadNotRecorded()
        {
            var baby = new BabyModel { DateOfBirth = DateTime.Today.AddMonths(-3) };

            Assert.Equal("Not recorded", baby.WeightText);
            Assert.Equal("Not recorded", baby.HeightText);
            Assert.False(baby.HasWeightToShow);
        }

        //In the device's culture, like the rest of the screen
        [Fact]
        public void MeasurementTexts_Measured_ShowTheValueAndUnit()
        {
            var baby = new BabyModel { DateOfBirth = DateTime.Today.AddMonths(-3), WeightInLbs = 13.25, HeightInFt = 2 };

            Assert.Equal($"{13.25.ToString(CultureInfo.CurrentCulture)} lbs", baby.WeightText);
            Assert.Equal("2 ft", baby.HeightText);
            Assert.True(baby.HasWeightToShow);
        }

        [Fact]
        public void HasWeightToShow_ExpectedBaby_IsFalse()
        {
            var baby = new BabyModel { DateOfBirth = DateTime.Today.AddDays(10), IsExpected = true, WeightInLbs = 7 };

            Assert.False(baby.HasWeightToShow);
        }

        [Theory]
        [InlineData(BabySex.Unknown, "3 months old")]
        [InlineData(BabySex.Girl, "Girl · 3 months old")]
        [InlineData(BabySex.Boy, "Boy · 3 months old")]
        public void ProfileHeaderText_NamesTheSexOnlyWhenKnown(BabySex sex, string expected)
        {
            var baby = new BabyModel { DateOfBirth = DateTime.Today.AddMonths(-3), Sex = sex };

            Assert.Equal(expected, baby.ProfileHeaderText);
        }
    }
}
