using GuardianAngel.Core.Models.Baby;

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
    }
}
