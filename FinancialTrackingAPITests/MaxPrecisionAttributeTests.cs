using FinancialTrackingAPI;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace FinancialTrackingAPITests
{
    public class MaxPrecisionAttributeTests
    {
        private class Sample
        {
            [MaxPrecision(2)]
            public decimal? Amount { get; set; }
        }

        private static ValidationResult? Validate(MaxPrecisionAttribute attribute, object? value)
            => attribute.GetValidationResult(value, new ValidationContext(new object()) { MemberName = "Amount", DisplayName = "Amount" });

        [Theory]
        [InlineData("12.99")]
        [InlineData("12.9")]
        [InlineData("12")]
        [InlineData("0")]
        [InlineData("-12.99")]
        [InlineData("12.990")] // trailing zeros don't count as precision
        [InlineData("12.9900000")]
        [InlineData("92233720368547758.07")]
        public void IsValid_WithinPrecision_Succeeds(string value)
            => Assert.Equal(ValidationResult.Success, Validate(new MaxPrecisionAttribute(2), decimal.Parse(value, CultureInfo.InvariantCulture)));

        [Theory]
        [InlineData("12.999")]
        [InlineData("0.001")]
        [InlineData("-12.991")]
        [InlineData("12.9901")]
        public void IsValid_BeyondPrecision_FailsOnMember(string value)
        {
            var result = Validate(new MaxPrecisionAttribute(2), decimal.Parse(value, CultureInfo.InvariantCulture));

            Assert.NotNull(result);
            Assert.Multiple(
                () => Assert.Equal(["Amount"], result.MemberNames),
                () => Assert.Equal("The field Amount must have no more than 2 decimal places.", result.ErrorMessage));
        }

        [Theory]
        [InlineData("2", true)]
        [InlineData("2.0", true)]
        [InlineData("2.5", false)]
        public void IsValid_WithZeroPrecision_AllowsOnlyWholeNumbers(string value, bool valid)
            => Assert.Equal(valid, Validate(new MaxPrecisionAttribute(0), decimal.Parse(value, CultureInfo.InvariantCulture)) == ValidationResult.Success);

        [Fact]
        public void IsValid_WithNull_Succeeds()
            => Assert.Equal(ValidationResult.Success, Validate(new MaxPrecisionAttribute(2), null));

        [Theory]
        [InlineData(12.999d)]
        [InlineData(12)]
        [InlineData("12.99")]
        public void IsValid_WithNonDecimal_Throws(object value)
            => Assert.Throws<InvalidOperationException>(() => Validate(new MaxPrecisionAttribute(2), value));

        [Fact]
        public void Constructor_WithNegativePrecision_Throws()
            => Assert.Throws<ArgumentOutOfRangeException>(() => new MaxPrecisionAttribute(-1));

        [Fact]
        public void Constructor_SetsMaxPrecision()
            => Assert.Equal(3, new MaxPrecisionAttribute(3).MaxPrecision);

        [Theory]
        [InlineData("12.99", true)]
        [InlineData("12.999", false)]
        public void Validator_UsesAttributeOnProperty(string value, bool valid)
        {
            var sample = new Sample { Amount = decimal.Parse(value, CultureInfo.InvariantCulture) };
            var results = new List<ValidationResult>();

            var isValid = Validator.TryValidateObject(sample, new ValidationContext(sample), results, validateAllProperties: true);

            Assert.Multiple(
                () => Assert.Equal(valid, isValid),
                () => Assert.Equal(valid ? [] : [nameof(Sample.Amount)], results.SelectMany(r => r.MemberNames)));
        }
    }
}
