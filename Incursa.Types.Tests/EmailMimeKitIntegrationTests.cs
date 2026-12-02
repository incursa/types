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

public sealed class OptionalEmailBoundaryTests
{
    [Theory]
    [InlineData("Jane Doe <Jane.Doe@Exámple.com>", "jane.doe@xn--exmple-qta.com")]
    [InlineData("Jane Doe (Sales) <Jane.Doe@example.com>", "jane.doe@example.com")]
    public void RichMailboxFormsReturnCanonicalCoreValues(string mailbox, string expected)
    {
        EmailAddress result = MimeKitEmailParser.Parse(mailbox);

        result.Value.ShouldBe(expected);
        result.GetType().Assembly.ShouldBe(typeof(EmailAddress).Assembly);
        JsonSerializer.Deserialize<EmailAddress>(JsonSerializer.Serialize(result)).ShouldBe(result);
    }

    [Fact]
    public void InternationalLocalAndDomainPartsUseTheCoreNormalizationContract()
    {
        EmailAddress result = MimeKitEmailParser.Parse("Δοκιμή <Δοκιμή@παράδειγμα.δοκιμή>");

        result.Value.ShouldStartWith("δοκιμή@xn--");
        EmailAddress.Parse(result.Value).ShouldBe(result);
    }

    [Fact]
    public void CoreParserPreservesPlatformExtractionForMultipleAddressText()
    {
        EmailAddress result = EmailAddress.Parse("jane@example.com, john@example.com");

        result.Value.ShouldBe("john@example.com");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void NullOrWhitespaceMailboxFailsAtTheIntegrationBoundary(string? value)
    {
        ArgumentException exception = Should.Throw<ArgumentException>(() => MimeKitEmailParser.Parse(value!));

        exception.ParamName.ShouldBe("value");
    }

    [Fact]
    public void MailboxListsAndMalformedTextAreNotAcceptedAsOneAddress()
    {
        Should.Throw<MimeKit.ParseException>(() => MimeKitEmailParser.Parse("jane@example.com, john@example.com"));
        Should.Throw<FormatException>(() => MimeKitEmailParser.Parse("Jane <not-an-address>"));
    }

    [Fact]
    public void CoreAssemblyDoesNotReferenceMimeKit()
    {
        Assembly coreAssembly = typeof(EmailAddress).Assembly;

        coreAssembly.GetReferencedAssemblies()
            .ShouldNotContain(reference => reference.Name == "MimeKit");
        typeof(MimeKitEmailParser).Assembly.GetReferencedAssemblies()
            .ShouldContain(reference => reference.Name == "MimeKit");
    }

    [Theory]
    [InlineData(".JSON", "application/json")]
    [InlineData(".unknown", "application/octet-stream")]
    public void BinaryFileMediaTypeInferenceIsCaseInsensitiveAndHasAnExplicitFallback(
        string extension,
        string expectedMediaType)
    {
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}{extension}");
        try
        {
            File.WriteAllBytes(path, [1, 2, 3]);

            BinaryFile.FromPath(path).ContentType.ShouldBe(expectedMediaType);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
