namespace Incursa;

/// <summary>Provides regional phone parsing using Google's numbering-plan metadata.</summary>
public static class PhoneNumberParser
{
    /// <summary>Parses and validates a number with the supplied default region.</summary>
    public static PhoneNumber Parse(string value, string defaultRegion)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(value));
        if (string.IsNullOrWhiteSpace(defaultRegion)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(defaultRegion));

        var utility = PhoneNumbers.PhoneNumberUtil.GetInstance();
        PhoneNumbers.PhoneNumber parsed;
        try
        {
            parsed = utility.Parse(value, defaultRegion);
        }
        catch (PhoneNumbers.NumberParseException exception)
        {
            throw new FormatException("Invalid phone number.", exception);
        }

        if (!utility.IsPossibleNumber(parsed) || !utility.IsValidNumber(parsed))
        {
            throw new FormatException("Invalid phone number.");
        }

        return PhoneNumber.FromE164(
            utility.Format(parsed, PhoneNumbers.PhoneNumberFormat.E164),
            utility.GetRegionCodeForNumber(parsed));
    }
}
