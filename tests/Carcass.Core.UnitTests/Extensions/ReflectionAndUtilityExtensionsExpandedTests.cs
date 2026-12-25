// MIT License
//
// Copyright (c) 2022-2026 Serhii Kokhan
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using Carcass.Core.Extensions;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Extensions;

public sealed class ReflectionAndUtilityExtensionsExpandedTests
{
    [Fact]
    public void GivenObjects_WhenInspectingNullAndReferences_ThenShouldReturnExpectedResults()
    {
        // Given
        object? nullValue = null;
        object value = new();
        string valueString = "value";

        // When & Then
        nullValue.IsNull().ShouldBeTrue();
        value.IsNotNull().ShouldBeTrue();
        value.IsSameReferenceAs(value).ShouldBeTrue();
        value.IsSameReferenceAs(new object()).ShouldBeFalse();
        ((string?) null).DefaultIfNull("fallback").ShouldBe("fallback");
        valueString.DefaultIfNull("fallback").ShouldBe("value");
        nullValue.ToNullString().ShouldBe(string.Empty);
        valueString.ToNullString().ShouldBe("value");
    }

    [Fact]
    public void GivenNullableValues_WhenUsingIfNotNull_ThenShouldExecuteOrSelectOnlyForValues()
    {
        // Given
        string? text = "value";
        string? missing = null;
        int? number = 5;
        int? missingNumber = null;
        List<string> observed = [];

        // When & Then
        text.IfNotNull(observed.Add);
        missing.IfNotNull(observed.Add);
        observed.ShouldBe(["value"]);
        number.IfNotNull(value => observed.Add(value.ToString(CultureInfo.InvariantCulture)));
        missingNumber.IfNotNull(value => observed.Add(value.ToString(CultureInfo.InvariantCulture)));
        missing.IfNotNull(value => value.ToUpperInvariant(), "fallback").ShouldBe("fallback");
        text.IfNotNull(value => value.Length, 0).ShouldBe(5);
        missing.IfNotNull(value => value.Length, 0).ShouldBe(0);
        number.IfNotNull(value => value * 2, 0).ShouldBe(10);
        missingNumber.IfNotNull(value => value * 2, 0).ShouldBe(0);
    }

    [Fact]
    public void GivenValue_WhenPipingApplyingAndConditionallyExecuting_ThenShouldReturnExpectedResults()
    {
        // Given
        int value = 2;
        List<int> observed = [];

        // When & Then
        value.Pipe(number => number * 3).ShouldBe(6);
        value.Apply(observed.Add).ShouldBe(2);
        value.If(true, observed.Add).ShouldBe(2);
        value.If(false, observed.Add).ShouldBe(2);
        value.If(number => number > 1, observed.Add).ShouldBe(2);
        value.If(number => number > 10, observed.Add).ShouldBe(2);
        observed.ShouldBe([2, 2, 2]);
    }

    [Fact]
    public void GivenPredicate_WhenThrowIf_ThenShouldThrowOnlyWhenPredicateMatches()
    {
        // Given
        int value = 3;

        // When & Then
        Should.Throw<InvalidOperationException>(() =>
            value.ThrowIf(number => number > 2, number => new InvalidOperationException($"bad {number}"))
        );
        Should.NotThrow(() => value.ThrowIf(number => number > 5, _ => new InvalidOperationException()));
        Should.Throw<ArgumentNullException>(() => value.ThrowIf(null!, _ => new InvalidOperationException()));
    }

    [Fact]
    public void GivenObjects_WhenDisposingAndCheckingMembership_ThenShouldReturnExpectedResults()
    {
        // Given
        Disposable disposable = new();
        object plain = new();
        string value = "b";

        // When & Then
        disposable.TryDispose().ShouldBeTrue();
        disposable.IsDisposed.ShouldBeTrue();
        plain.TryDispose().ShouldBeFalse();
        value.IsIn("a", "b").ShouldBeTrue();
        value.IsIn("x", "y").ShouldBeFalse();
        value.IsNotIn("x", "y").ShouldBeTrue();
        ((object) "value").As<string>().ShouldBe("value");
        plain.As<string>().ShouldBeNull();
    }

    [Fact]
    public void GivenTypes_WhenInspectingCategories_ThenShouldReturnExpectedResults()
    {
        // When & Then
        typeof(int?).UnwrapNullable().ShouldBe(typeof(int));
        typeof(int).UnwrapNullable().ShouldBe(typeof(int));
        typeof(string).IsString().ShouldBeTrue();
        typeof(int).IsString().ShouldBeFalse();
        typeof(bool).IsBoolean().ShouldBeTrue();
        typeof(bool?).IsBoolean().ShouldBeTrue();
        typeof(int).IsInteger().ShouldBeTrue();
        typeof(double).IsInteger().ShouldBeFalse();
        typeof(double).IsFloatingPoint().ShouldBeTrue();
        typeof(decimal).IsFloatingPoint().ShouldBeTrue();
        typeof(DateTime).IsDateTime().ShouldBeTrue();
        typeof(DateOnly).IsDateTime().ShouldBeTrue();
        typeof(TimeSpan).IsDateTime().ShouldBeTrue();
        typeof(int).IsDateTime().ShouldBeFalse();
        typeof(Math).IsStatic().ShouldBeTrue();
        typeof(string).IsStatic().ShouldBeFalse();
    }

    [Fact]
    public void GivenTypes_WhenInspectingInheritanceAndInterfaces_ThenShouldReturnExpectedResults()
    {
        // When & Then
        typeof(List<int>).IsDerivedFrom<IEnumerable<int>>().ShouldBeTrue();
        typeof(List<int>).IsDerivedFrom<List<int>>().ShouldBeFalse();
        typeof(List<int>).IsSubclassOfRawGeneric(typeof(List<>)).ShouldBeTrue();
        typeof(string).IsSubclassOfRawGeneric(typeof(List<>)).ShouldBeFalse();
        typeof(List<int>).GetAllBaseTypes().ShouldContain(typeof(object));
        typeof(List<int>).GetEnumerableElementType().ShouldBe(typeof(int));
        typeof(string[]).GetEnumerableElementType().ShouldBe(typeof(string));
        typeof(int).GetEnumerableElementType().ShouldBeNull();
        Should.Throw<ArgumentException>(() => typeof(List<int>).IsSubclassOfRawGeneric(typeof(List<int>)));
    }

    [Fact]
    public void GivenTypes_WhenConstructingInstances_ThenShouldReturnInstancesOrThrow()
    {
        // When & Then
        typeof(Constructible).HasDefaultConstructor().ShouldBeTrue();
        typeof(NoDefaultConstructor).HasDefaultConstructor().ShouldBeFalse();
        Constructible parameterless = (Constructible) typeof(Constructible).CreateInstance();
        parameterless.Value.ShouldBe(0);
        Constructible withArgument = (Constructible) typeof(Constructible).CreateInstance(42);
        withArgument.Value.ShouldBe(42);
        Should.Throw<MissingMethodException>(() => typeof(NoDefaultConstructor).CreateInstance());
    }

    [Fact]
    public void GivenDecoratedMembers_WhenReadingAttributes_ThenShouldReturnExpectedAttributes()
    {
        // Given
        PropertyInfo property = typeof(DecoratedType).GetProperty(nameof(DecoratedType.Name))!;
        MethodInfo method = typeof(DecoratedType).GetMethod(nameof(DecoratedType.Run))!;
        Type type = typeof(DecoratedType);

        // When & Then
        property.GetAttribute<SampleAttribute>()!.Name.ShouldBe("property");
        property.GetAttributes<SampleAttribute>().Count.ShouldBe(1);
        property.HasAttribute<SampleAttribute>().ShouldBeTrue();
        method.GetAttribute<SampleAttribute>()!.Name.ShouldBe("method");
        type.GetPropertiesWithAttribute<SampleAttribute>().Select(item => item.Name).ShouldBe(["Name"]);
        type.GetMethodsWithAttribute<SampleAttribute>().Select(item => item.Name).ShouldBe(["Run"]);
        typeof(List<int>).GetProperty("Item")!.IsIndexer().ShouldBeTrue();
        property.IsIndexer().ShouldBeFalse();
    }

    [Fact]
    public void GivenObject_WhenReadingAndWritingPropertiesByReflection_ThenShouldReturnExpectedResults()
    {
        // Given
        DecoratedType instance = new();

        // When
        object? value = instance.GetPropertyValue(nameof(DecoratedType.Name));
        bool found = instance.TryGetPropertyValue(nameof(DecoratedType.Name), out object? foundValue);
        bool missing = instance.TryGetPropertyValue("Missing", out _);
        bool updated = instance.TrySetPropertyValue(nameof(DecoratedType.Name), "changed");

        // Then
        value.ShouldBe("initial");
        found.ShouldBeTrue();
        foundValue.ShouldBe("initial");
        missing.ShouldBeFalse();
        updated.ShouldBeTrue();
        instance.Name.ShouldBe("changed");
        Should.Throw<ArgumentException>(() => instance.GetPropertyValue("Missing"));
        ((object?) null).GetPropertyValue(nameof(DecoratedType.Name)).ShouldBeNull();
        instance.TrySetPropertyValue("Missing", 1).ShouldBeFalse();
    }

    [Fact]
    public void GivenAssembly_WhenInspecting_ThenShouldReturnSafeTypesAndMetadata()
    {
        // Given
        Assembly assembly = typeof(ReflectionAndUtilityExtensionsExpandedTests).Assembly;

        // When & Then
        assembly.GetTypesSafely().ShouldContain(typeof(ReflectionAndUtilityExtensionsExpandedTests));
        assembly.GetVersionString().ShouldNotBeNullOrWhiteSpace();
        assembly.GetAttributes<AssemblyDescriptionAttribute>().ShouldNotBeNull();
        typeof(ReflectionAndUtilityExtensionsExpandedTests).Assembly
            .GetAttribute<ObsoleteAttribute>()
            .ShouldBeNull();
    }

    [Fact]
    public void GivenEnumValues_WhenInspecting_ThenShouldReturnDescriptionsAndFlags()
    {
        // When & Then
        SampleEnum.First.GetDescription().ShouldBe("First value");
        SampleEnum.First.HasDescription().ShouldBeTrue();
        SampleEnum.Second.HasDescription().ShouldBeFalse();
        SampleEnum.First.GetDisplayName().ShouldBe("First value");
        SampleEnum.Second.GetDisplayName().ShouldBe("Second");
        SampleEnum.First.IsDefined().ShouldBeTrue();
        (SampleFlags.Read | SampleFlags.Write).GetFlags().ShouldBe([SampleFlags.Read, SampleFlags.Write]);
        SampleFlags.None.GetFlags().ShouldBeEmpty();
    }

    [Fact]
    public void GivenEnumStrings_WhenParsing_ThenShouldReturnParsedOrFallbackValues()
    {
        // When & Then
        "First".ParseEnum(SampleEnum.Second).ShouldBe(SampleEnum.First);
        "first".ParseEnum(SampleEnum.Second).ShouldBe(SampleEnum.First);
        "invalid".ParseEnum(SampleEnum.Second).ShouldBe(SampleEnum.Second);
        "First".TryParseEnum(out SampleEnum parsed).ShouldBeTrue();
        parsed.ShouldBe(SampleEnum.First);
        "invalid".TryParseEnum(out SampleEnum _).ShouldBeFalse();
        ((string?) null).TryParseEnum(out SampleEnum _).ShouldBeFalse();
    }

    [Fact]
    public void GivenExceptions_WhenInspectingChain_ThenShouldReturnDetails()
    {
        // Given
        Exception exception = new InvalidOperationException(
            "outer",
            new ArgumentException("middle", new FormatException("inner"))
        );

        // When & Then
        exception.GetInnermostException().Message.ShouldBe("inner");
        exception.GetAllMessages().ShouldBe(["outer", "middle", "inner"]);
        exception.HasInnerException<FormatException>().ShouldBeTrue();
        exception.HasInnerException<OperationCanceledException>().ShouldBeFalse();
        string log = exception.ToLogString();
        log.ShouldContain("outer");
        log.ShouldContain("middle");
        log.ShouldContain("inner");
        Should.Throw<ArgumentNullException>(() => ((Exception) null!).GetInnermostException());
        Should.Throw<ArgumentNullException>(() => ((Exception) null!).GetAllMessages());
    }

    private sealed class Disposable : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose() =>
            IsDisposed = true;
    }

    private sealed class Constructible
    {
        public Constructible()
        {
        }

        public Constructible(int value) =>
            Value = value;

        public int Value { get; }
    }

    private sealed class NoDefaultConstructor
    {
        public NoDefaultConstructor(int value) =>
            Value = value;

        public int Value { get; }
    }

    [AttributeUsage(AttributeTargets.All)]
    private sealed class SampleAttribute : Attribute
    {
        public SampleAttribute(string name) =>
            Name = name;

        public string Name { get; }
    }

    private sealed class DecoratedType
    {
        [Sample("property")]
        public string Name { get; set; } = "initial";

        [Sample("method")]
        public void Run() =>
            _ = Name;
    }

    private enum SampleEnum
    {
        [Description("First value")]
        First,

        Second
    }

    [Flags]
    private enum SampleFlags
    {
        None = 0,
        Read = 1,
        Write = 2
    }
}