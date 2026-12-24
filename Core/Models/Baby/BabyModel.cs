namespace GuardianAngel.Core.Models.Baby
{
    public class BabyModel
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; } //The due date while the baby is expected
        public BabySex Sex { get; set; }
        public bool IsExpected { get; set; } //Set and cleared by the parent; a due date going by never does
        public double WeightInLbs { get; set; }
        public double HeightInFt { get; set; }

        //The day each measurement last changed. Set only by BabyProfileService; empty while the value is 0 (not measured)
        //and for values saved before the dates existed.
        public DateTime? WeightUpdatedOn { get; set; }
        public DateTime? HeightUpdatedOn { get; set; }
        public DateTime? LastFeed { get; set; } //Empty, like LastSleep, while the baby is expected
        public DateTime? LastSleep { get; set; }

        //A future date on a profile not flagged as expected (stored before the flag existed) reads as expected too
        public bool IsBorn => !IsExpected && DateOfBirth.Date <= DateTime.Today;

        //Computed for display only, never stored, so the age can't go stale as the baby grows.
        //An expected baby counts down to the due date, and after it says how long ago that was.
        public string AgeText
        {
            get
            {
                DateTime dateOfBirth = DateOfBirth.Date;
                DateTime today = DateTime.Today;

                if (IsBorn)
                    return dateOfBirth == today ? "Born today" : $"{FormatSpan(dateOfBirth, today)} old";

                if (dateOfBirth == today)
                    return "Baby due today";

                return dateOfBirth > today
                    ? $"Baby due in {FormatSpan(today, dateOfBirth)}"
                    : $"Due date was {FormatSpan(dateOfBirth, today)} ago";
            }
        }

        //The rest of the display text is computed for the same reason. A 0 means not measured, so it is never shown as a value
        public string WeightText => WeightInLbs == 0 ? "Not recorded" : $"{WeightInLbs:0.##} lbs";
        public string HeightText => HeightInFt == 0 ? "Not recorded" : $"{HeightInFt:0.##} ft";
        public bool HasWeightToShow => IsBorn && WeightInLbs != 0;

        //The line under the name on the profile
        public string ProfileHeaderText => Sex switch
        {
            BabySex.Girl => $"Girl · {AgeText}",
            BabySex.Boy => $"Boy · {AgeText}",
            _ => AgeText
        };

        //Days under 1 month, months under 2 years, then years and months
        private static string FormatSpan(DateTime from, DateTime to)
        {
            int totalMonths = (to.Year - from.Year) * 12 + to.Month - from.Month;

            if (from.AddMonths(totalMonths) > to) //The month anniversary hasn't come around yet
                totalMonths--;

            if (totalMonths < 1)
                return Pluralize((to - from).Days, "day");

            if (totalMonths < 24)
                return Pluralize(totalMonths, "month");

            int years = totalMonths / 12;
            int months = totalMonths % 12;

            return months == 0
                ? Pluralize(years, "year")
                : $"{Pluralize(years, "year")}, {Pluralize(months, "month")}";
        }

        private static string Pluralize(int count, string unit) => count == 1 ? $"1 {unit}" : $"{count} {unit}s";
    }
}
