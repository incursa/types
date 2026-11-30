namespace Incursa;

public readonly partial record struct PhoneNumber
{
    private static partial void ProcessValue(string value, out string number, out string? regionCode)
    {
        CompatGuard.ThrowIfNullOrWhiteSpace(value);
        if (value[0] != '+' || value.Length is < 3 or > 16)
        {
            throw new FormatException("A phone number must be canonical E.164 text.");
        }

        for (int index = 1; index < value.Length; index++)
        {
            if (value[index] is < '0' or > '9')
            {
                throw new FormatException("A phone number must be canonical E.164 text.");
            }
        }

        number = value;
        regionCode = null;
    }
}
