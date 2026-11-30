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

[JsonConverter(typeof(EncryptedStringJsonConverter))]
[TypeConverter(typeof(EncryptedStringTypeConverter))]
public readonly partial record struct EncryptedString
        : IComparable,
          IComparable<EncryptedString>,
          IEquatable<EncryptedString>
#if NET8_0_OR_GREATER
          ,
          IParsable<EncryptedString>
#endif
{
    private EncryptedString(string value)
    {
        CompatGuard.ThrowIfNullOrWhiteSpace(value);
        Value = value;
        ProcessValue(value);
    }

    public string Value { get; init; }

    public bool IsEmpty => string.IsNullOrEmpty(this.Value);

    static partial void ProcessValue(string value);

    public static EncryptedString From(string value) => new(value);

    public override string ToString() => this.Value ?? string.Empty;

    public bool Equals(EncryptedString other)
    {
        return string.Equals(this.ToString(), other.ToString(), StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        return StringComparer.Ordinal.GetHashCode(this.ToString());
    }

    public int CompareTo(EncryptedString other)
    {
        return string.Compare(this.ToString(), other.ToString(), StringComparison.Ordinal);
    }

    public int CompareTo(object? obj)
    {
        return obj is EncryptedString id
            ? string.Compare(this.ToString(), id.ToString(), StringComparison.Ordinal)
            : string.Compare(this.ToString(), obj?.ToString(), StringComparison.Ordinal);
    }

    public static bool operator <(EncryptedString left, EncryptedString right) => left.CompareTo(right) < 0;

    public static bool operator <=(EncryptedString left, EncryptedString right) => left.CompareTo(right) <= 0;

    public static bool operator >(EncryptedString left, EncryptedString right) => left.CompareTo(right) > 0;

    public static bool operator >=(EncryptedString left, EncryptedString right) => left.CompareTo(right) >= 0;

    public static bool TryParse([NotNullWhen(true)] string? value, [MaybeNullWhen(false)][NotNullWhen(true)] out EncryptedString result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        try
        {
            result = new EncryptedString(value!);
            return true;
        }
        catch
        {
            result = default;
            return false;
        }
    }

    public static bool TryParse([NotNullWhen(true)] string? value, IFormatProvider? provider, [MaybeNullWhen(false)][NotNullWhen(true)] out EncryptedString result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        try
        {
            result = new EncryptedString(value!);
            return true;
        }
        catch
        {
            result = default;
            return false;
        }
    }

    public static EncryptedString? TryParse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (EncryptedString.TryParse(value, out EncryptedString result))
        {
            return result;
        }

        return null;
    }

    public static EncryptedString Parse(string value)
    {
        CompatGuard.ThrowIfNullOrWhiteSpace(value);

        return new EncryptedString(value);
    }

    public static EncryptedString Parse(string value, IFormatProvider? provider)
    {
        CompatGuard.ThrowIfNullOrWhiteSpace(value);

        return new EncryptedString(value);
    }

    public static EncryptedString GenerateRandom()
    {
        byte[] random = new byte[32];
        using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
        {
            generator.GetBytes(random);
        }
        return new EncryptedString(Convert.ToBase64String(random));
    }

    public class EncryptedStringJsonConverter : JsonConverter<EncryptedString>
    {
        public override EncryptedString Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var s = reader.GetString();

            if (!string.IsNullOrEmpty(s) && EncryptedString.TryParse(s, out EncryptedString result))
            {
                return result;
            }

            throw new JsonException();
        }

        public override void Write(Utf8JsonWriter writer, EncryptedString value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.Value);

        public override void WriteAsPropertyName(Utf8JsonWriter writer, EncryptedString value, JsonSerializerOptions options) =>
            writer.WritePropertyName(value.Value);

        public override EncryptedString ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return Read(ref reader, typeToConvert, options);
        }
    }

    // TypeConverter for EncryptedString to and from string
    public class EncryptedStringTypeConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        public override bool CanConvertTo(ITypeDescriptorContext? context, [NotNullWhen(true)] Type? destinationType) =>
            destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string s)
            {
                return EncryptedString.TryParse(s) ?? throw new FormatException($"Invalid EncryptedString value '{s}'.");
            }

            return base.ConvertFrom(context, culture, value);
        }

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            if (value is EncryptedString type && destinationType == typeof(string))
            {
                return type.ToString();
            }

            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
