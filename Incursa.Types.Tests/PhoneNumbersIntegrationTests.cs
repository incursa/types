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

using System.Reflection;
using System.Text.Json;

namespace Incursa.Types.Tests;

public sealed class OptionalPhoneNumberBoundaryTests
{
    [Theory]
    [InlineData("(415) 555-2671", "US", "+14155552671", "US")]
    [InlineData("020 7031 3000", "GB", "+442070313000", "GB")]
    [InlineData("+44 20 7031 3000", "US", "+442070313000", "GB")]
    public void RegionalFormsReturnCanonicalCoreValues(
        string input,
        string defaultRegion,
        string expectedValue,
        string expectedRegion)
    {
        PhoneNumber result = PhoneNumberParser.Parse(input, defaultRegion);

        result.Value.ShouldBe(expectedValue);
        result.RegionCode.ShouldBe(expectedRegion);
        result.GetType().Assembly.ShouldBe(typeof(PhoneNumber).Assembly);
        JsonSerializer.Deserialize<PhoneNumber>(JsonSerializer.Serialize(result)).ShouldBe(result);
    }

    [Theory]
    [InlineData(null, "US", "value")]
    [InlineData("", "US", "value")]
    [InlineData(" ", "US", "value")]
    [InlineData("+14155552671", null, "defaultRegion")]
    [InlineData("+14155552671", "", "defaultRegion")]
    [InlineData("+14155552671", " ", "defaultRegion")]
    public void MissingInputsFailAtTheIntegrationBoundary(
        string? value,
        string? defaultRegion,
        string expectedParameter)
    {
        ArgumentException exception = Should.Throw<ArgumentException>(
            () => PhoneNumberParser.Parse(value!, defaultRegion!));

        exception.ParamName.ShouldBe(expectedParameter);
    }

    [Theory]
    [InlineData("not-a-number", "US")]
    [InlineData("999", "GB")]
    public void MalformedOrInvalidNumbersFailAtTheIntegrationBoundary(string value, string defaultRegion)
    {
        Should.Throw<FormatException>(() => PhoneNumberParser.Parse(value, defaultRegion));
    }

    [Theory]
    [InlineData("+00")]
    [InlineData("+01")]
    public void CoreAcceptsProjectCanonicalShapesWithoutCountryCodeValidation(string value)
    {
        PhoneNumber.Parse(value).Value.ShouldBe(value);
        Should.Throw<FormatException>(() => PhoneNumberParser.Parse(value, "US"));
    }

    [Fact]
    public void CoreValidationDoesNotClaimAllocationValidation()
    {
        const string structurallyValidButUnallocated = "+10000000000";

        PhoneNumber.Parse(structurallyValidButUnallocated).Value.ShouldBe(structurallyValidButUnallocated);
        Should.Throw<FormatException>(
            () => PhoneNumberParser.Parse(structurallyValidButUnallocated, "US"));
    }

    [Fact]
    public void CoreAssemblyDoesNotReferenceLibPhoneNumber()
    {
        Assembly coreAssembly = typeof(PhoneNumber).Assembly;

        coreAssembly.GetReferencedAssemblies()
            .ShouldNotContain(reference => reference.Name == "PhoneNumbers");
        typeof(PhoneNumberParser).Assembly.GetReferencedAssemblies()
            .ShouldContain(reference => reference.Name == "PhoneNumbers");
    }
}
