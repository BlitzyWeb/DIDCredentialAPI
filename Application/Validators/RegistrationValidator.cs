using System.Text.RegularExpressions;
using DID.Application.DTOs;

namespace DID.Application.Validators;

public static partial class RegistrationValidator
{
    public static IReadOnlyCollection<string> Validate(RegisterCustomerRequest request)
    {
        var errors = new List<string>();

        if (!DigitsRegex().IsMatch(request.Bvn) || request.Bvn.Length != 11)
        {
            errors.Add("BVN must contain exactly 11 digits.");
        }

        if (!DigitsRegex().IsMatch(request.Nin) || request.Nin.Length != 11)
        {
            errors.Add("NIN must contain exactly 11 digits.");
        }

        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length < 3)
        {
            errors.Add("Full name is required.");
        }

        if (request.DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-16)) || request.DateOfBirth < DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-120)))
        {
            errors.Add("Date of birth is outside the supported range.");
        }

        if (string.IsNullOrWhiteSpace(request.PhoneNumber) || request.PhoneNumber.Trim().Length < 7)
        {
            errors.Add("A valid phone number is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Pin) || request.Pin.Length < 4 || request.Pin.Length > 12 || !DigitsRegex().IsMatch(request.Pin))
        {
            errors.Add("PIN must contain 4 to 12 digits.");
        }

        return errors;
    }

    [GeneratedRegex("^\\d+$")]
    private static partial Regex DigitsRegex();
}
