using GuardianAngel.Core.Services.Baby;
using System.Globalization;

namespace GuardianAngel.Tests.Services.Baby
{
    //The weight and height text on the profile form, on devices whose decimal separator is a point and on devices where it is a comma
    public class MeasurementInputTests : IDisposable
    {
        private readonly CultureInfo _originalCulture = CultureInfo.CurrentCulture;

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _originalCulture;
        }

        [Theory]
        [InlineData("en-US", "7.5")]
        [InlineData("pt-BR", "7,5")]
        [InlineData("de-DE", "7,5")]
        public void Format_ThenTryParse_KeepsTheValue(string culture, string expectedText)
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            string text = MeasurementInput.Format(7.5);

            Assert.Equal(expectedText, text);
            Assert.True(MeasurementInput.TryParse(text, out double value));
            Assert.Equal(7.5, value);
        }

        [Theory]
        [InlineData("en-US", "7.5")]
        [InlineData("en-US", "7,5")]
        [InlineData("pt-BR", "7.5")]
        [InlineData("pt-BR", "7,5")]
        [InlineData("de-DE", "7.5")]
        [InlineData("de-DE", "7,5")]
        public void TryParse_PointOrComma_IsTheDecimalSeparator(string culture, string text)
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.True(MeasurementInput.TryParse(text, out double value));
            Assert.Equal(7.5, value);
        }

        [Fact]
        public void TryParse_TheCulturesOwnSeparator_IsTheDecimalSeparator()
        {
            var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.NumberFormat.NumberDecimalSeparator = "\u066B"; //The Arabic decimal separator
            CultureInfo.CurrentCulture = culture;

            Assert.True(MeasurementInput.TryParse("7\u066B5", out double value));
            Assert.Equal(7.5, value);
        }

        [Theory]
        [InlineData("7", 7)]
        [InlineData("0", 0)]
        [InlineData(".5", 0.5)]
        [InlineData(" 7.25 ", 7.25)]
        public void TryParse_PlainNumber_IsAccepted(string text, double expected)
        {
            Assert.True(MeasurementInput.TryParse(text, out double value));
            Assert.Equal(expected, value);
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void TryParse_TwoSeparators_IsRefused(string culture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.False(MeasurementInput.TryParse("1,234.5", out _));
            Assert.False(MeasurementInput.TryParse("1.234,5", out _));
            Assert.False(MeasurementInput.TryParse("7..5", out _));
            Assert.False(MeasurementInput.TryParse("7,5,0", out _));
        }

        //A field left empty is a value that wasn't measured
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void TryParse_Empty_IsZero(string? text)
        {
            Assert.True(MeasurementInput.TryParse(text, out double value));
            Assert.Equal(0, value);
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void Format_Zero_IsEmpty(string culture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.Equal(string.Empty, MeasurementInput.Format(0));
        }

        [Theory]
        [InlineData(".")]
        [InlineData("abc")]
        [InlineData("-1")]
        [InlineData("+1")]
        [InlineData("1e3")]
        [InlineData("7 5")]
        [InlineData("NaN")]
        [InlineData("Infinity")]
        public void TryParse_NotAPositiveNumber_IsRefused(string? text)
        {
            Assert.False(MeasurementInput.TryParse(text, out _));
        }

        [Theory]
        [InlineData(12, "12")]
        [InlineData(7.25, "7.25")]
        [InlineData(2.1, "2.1")]
        public void Format_ShowsUpToTwoDecimals(double value, string expected)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            Assert.Equal(expected, MeasurementInput.Format(value));
        }
    }
}
