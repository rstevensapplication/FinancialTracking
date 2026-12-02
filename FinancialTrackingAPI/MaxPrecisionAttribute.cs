using System.ComponentModel.DataAnnotations;
using System.Numerics;

namespace FinancialTrackingAPI
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public class MaxPrecisionAttribute : ValidationAttribute
    {
        public int MaxPrecision { get; }

        public MaxPrecisionAttribute(int maxPrecision) : base("The field {0} must have no more than {1} decimal places.")
        {
            if (maxPrecision < 0) throw new ArgumentOutOfRangeException("Max precision must be non-negative");
            MaxPrecision = maxPrecision;
        }

        public override string FormatErrorMessage(string name)
            => string.Format(ErrorMessageString, name, MaxPrecision);

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is null) return ValidationResult.Success;

            if (value is not decimal d)
                throw new InvalidOperationException($"{nameof(MaxPrecisionAttribute)} only supports decimal properties.");

            return decimal.Round(d, MaxPrecision) == d
                ? ValidationResult.Success
                : new ValidationResult(
                    FormatErrorMessage(validationContext.DisplayName),
                    [validationContext.MemberName!]);
        }

    }
}
