// Copyright (c) Samuel McAravey
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System.ComponentModel;
using System.Globalization;
using System.Security.Cryptography;



#nullable enable

namespace Incursa;

[JsonConverter(typeof(PhoneNumberJsonConverter))]
[TypeConverter(typeof(PhoneNumberTypeConverter))]
public readonly partial record struct PhoneNumber
        : IComparable,
          IComparable<PhoneNumber>,
          IEquatable<PhoneNumber>
#if NET8_0_OR_GREATER
          ,
          IParsable<PhoneNumber>
#endif
{
    private PhoneNumber(string value, string? regionCode = null)
    {
        CompatGuard.ThrowIfNullOrWhiteSpace(value);
        ProcessValue(value, out string number, out string? region);
        Value = number;
        Number = number;
        RegionCode = regionCode ?? region;
    }

    public string Value { get; init; }

    public string Number { get; init; }

    public string? RegionCode { get; init; }

    private static partial void ProcessValue(string value, out string number, out string? regionCode);

    public static PhoneNumber From(string value) => new(value);

    /// <summary>Creates a phone number from canonical E.164 text.</summary>
    public static PhoneNumber FromE164(string value) => new(value);

    /// <summary>Creates a phone number from canonical E.164 text with optional parser supplied region metadata.</summary>
    public static PhoneNumber FromE164(string value, string? regionCode) => new(value, regionCode);

    public override string ToString() => Value ?? string.Empty;

    public bool Equals(PhoneNumber other)
    {
        return string.Equals(this.ToString(), other.ToString(), StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        return StringComparer.Ordinal.GetHashCode(this.ToString());
    }

    public int CompareTo(PhoneNumber other)
    {
        return string.Compare(this.ToString(), other.ToString(), StringComparison.Ordinal);
    }

    public int CompareTo(object? obj)
    {
        return obj is PhoneNumber id
            ? string.Compare(this.ToString(), id.ToString(), StringComparison.Ordinal)
            : string.Compare(this.ToString(), obj?.ToString(), StringComparison.Ordinal);
    }

    public static bool operator <(PhoneNumber left, PhoneNumber right) => left.CompareTo(right) < 0;

    public static bool operator <=(PhoneNumber left, PhoneNumber right) => left.CompareTo(right) <= 0;

    public static bool operator >(PhoneNumber left, PhoneNumber right) => left.CompareTo(right) > 0;

    public static bool operator >=(PhoneNumber left, PhoneNumber right) => left.CompareTo(right) >= 0;

    public static bool TryParse([NotNullWhen(true)] string? value, [MaybeNullWhen(false)][NotNullWhen(true)] out PhoneNumber result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        try
        {
            result = new PhoneNumber(value!);
            return true;
        }
        catch
        {
            result = default;
            return false;
        }
    }

    public static bool TryParse([NotNullWhen(true)] string? value, IFormatProvider? provider, [MaybeNullWhen(false)][NotNullWhen(true)] out PhoneNumber result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        try
        {
            result = new PhoneNumber(value!);
            return true;
        }
        catch
        {
            result = default;
            return false;
        }
    }

    public static PhoneNumber? TryParse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (PhoneNumber.TryParse(value, out PhoneNumber result))
        {
            return result;
        }

        return null;
    }

    public static PhoneNumber Parse(string value)
    {
        CompatGuard.ThrowIfNullOrWhiteSpace(value);

        return new PhoneNumber(value);
    }

    public static PhoneNumber Parse(string value, IFormatProvider? provider)
    {
        CompatGuard.ThrowIfNullOrWhiteSpace(value);

        return new PhoneNumber(value);
    }

    public static PhoneNumber GenerateRandom()
    {
        byte[] randomByte = new byte[1];
        using (RandomNumberGenerator random = RandomNumberGenerator.Create())
        {
            random.GetBytes(randomByte);
        }

        int index = randomByte[0] % ValidSeedNumbers.Length;
        return new PhoneNumber(ValidSeedNumbers[index]);
    }

    private static readonly string[] ValidSeedNumbers =
    [
        "+12025550123",
        "+14155552671",
        "+442070313000",
        "+61293744000",
    ];

    public class PhoneNumberJsonConverter : JsonConverter<PhoneNumber>
    {
        public override PhoneNumber Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var s = reader.GetString();

            if (!string.IsNullOrEmpty(s) && PhoneNumber.TryParse(s, out PhoneNumber result))
            {
                return result;
            }

            throw new JsonException();
        }

        public override void Write(Utf8JsonWriter writer, PhoneNumber value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.Value);

        public override void WriteAsPropertyName(Utf8JsonWriter writer, PhoneNumber value, JsonSerializerOptions options) =>
            writer.WritePropertyName(value.Value);

        public override PhoneNumber ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return Read(ref reader, typeToConvert, options);
        }
    }

    // TypeConverter for PhoneNumber to and from string
    public class PhoneNumberTypeConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        public override bool CanConvertTo(ITypeDescriptorContext? context, [NotNullWhen(true)] Type? destinationType) =>
            destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string s)
            {
                return PhoneNumber.TryParse(s) ?? throw new FormatException($"Invalid PhoneNumber value '{s}'.");
            }

            return base.ConvertFrom(context, culture, value);
        }

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            if (value is PhoneNumber type && destinationType == typeof(string))
            {
                return type.ToString();
            }

            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
