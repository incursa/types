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

namespace Incursa;

/// <summary>
/// This represents a period of time that is recurring, defined using a cron expression.
/// </summary>
[JsonConverter(typeof(RecurringPeriodJsonConverter))]
public readonly record struct RecurringPeriod
{
    public RecurringPeriod(string expression)
    {
        CompatGuard.ThrowIfNullOrWhiteSpace(expression);
        this.Expression = expression;
    }

    /// <summary>Gets the cron expression text without assigning a dialect or evaluator.</summary>
    public string Expression { get; }

    public override string ToString() => this.Expression ?? string.Empty;

    public static RecurringPeriod? TryParse(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : new RecurringPeriod(value);
    }

    public static bool TryParse(string value, out RecurringPeriod result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        result = new RecurringPeriod(value);
        return true;
    }

    public static RecurringPeriod Parse(string value)
    {
        return new RecurringPeriod(value);
    }

    public class RecurringPeriodJsonConverter : JsonConverter<RecurringPeriod>
    {
        public override RecurringPeriod Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (TryParse(reader.GetString(), out RecurringPeriod recurringPeriod))
            {
                return recurringPeriod;
            }

            throw new JsonException();
        }

        public override void Write(Utf8JsonWriter writer, RecurringPeriod value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }
}
