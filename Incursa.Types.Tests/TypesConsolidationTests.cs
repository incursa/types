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

namespace Incursa.Types.Tests;

public sealed class PrimitiveConsolidationTests
{
    private static readonly Type[] PrimitiveTypes =
    [
        typeof(BigDecimal),
        typeof(BigDecimalProfile),
        typeof(CalendarDuration),
        typeof(CurrencyCode),
        typeof(Duration),
        typeof(ElapsedDuration),
        typeof(ExactPeriod),
        typeof(FastId),
        typeof(LocalDateTime),
        typeof(LocalTimeResolution),
        typeof(Maybe<>),
        typeof(Money),
        typeof(Percentage),
        typeof(Period),
        typeof(ShortCode),
    ];

    [Fact]
    public void ValueTypesAreDefinedByTheTypesAssembly()
    {
        Assembly typesAssembly = typeof(FastId).Assembly;

        typesAssembly.GetName().Name.ShouldBe("Incursa.Types");
        PrimitiveTypes.ShouldAllBe(type => type.Assembly == typesAssembly);
        typeof(BinaryFile).Assembly.ShouldBe(typesAssembly);
    }

    [Fact]
    public void TypesAssemblyDoesNotReferenceTheRemovedPrimitivesAssembly()
    {
        typeof(BinaryFile).Assembly.GetReferencedAssemblies()
            .ShouldNotContain(reference => reference.Name == "Incursa.Types.Primitives");
    }

    [Fact]
    public void ConsolidatedTypesAssemblyHasNoPrimitivesPackageReference()
    {
        Type? resolvedType = Type.GetType("Incursa.Money, Incursa.Types", throwOnError: true);
        resolvedType.ShouldBe(typeof(Money));
    }
}
