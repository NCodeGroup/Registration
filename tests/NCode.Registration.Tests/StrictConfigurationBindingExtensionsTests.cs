// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using NCode.Registration.Tests.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests;

public sealed class StrictConfigurationBindingExtensionsTests
{
    #region BindStrictly Tests

    [Fact]
    public void BindStrictly_WhenSectionIsNull_Throws()
    {
        var instance = new SampleOptions();

        var exception = Assert.Throws<ArgumentNullException>(() =>
            StrictConfigurationBindingExtensions.BindStrictly(null!, instance)
        );

        Assert.Equal("section", exception.ParamName);
    }

    [Fact]
    public void BindStrictly_WhenInstanceIsNull_Throws()
    {
        var section = CreateSection([]);

        var exception = Assert.Throws<ArgumentNullException>(() => section.BindStrictly(null!));

        Assert.Equal("instance", exception.ParamName);
    }

    [Fact]
    public void BindStrictly_WhenEveryKeyMaps_BindsTheValues()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Name"] = "acme",
                ["Sample:Nested:Count"] = "3",
            }
        );
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        Assert.Equal("acme", instance.Name);
        Assert.Equal(3, instance.Nested.Count);
    }

    [Fact]
    public void BindStrictly_WhenSectionIsAbsent_LeavesDefaults()
    {
        var section = CreateSection([]);
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        Assert.Equal("default", instance.Name);
        Assert.Equal(0, instance.Nested.Count);
    }

    [Fact]
    public void BindStrictly_WhenKeyMapsToNothing_ThrowsNamingTheSectionTypeAndKey()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Nmae"] = "acme" });

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.Contains("'Sample'", exception.Message, StringComparison.Ordinal);
        Assert.Contains(
            "does not match SampleOptions:",
            exception.Message,
            StringComparison.Ordinal
        );
        Assert.Contains(
            "- 'Sample:Nmae': no property of SampleOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void BindStrictly_WhenNestedKeyMapsToNothing_Throws()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Nested:Total"] = "3" }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.Contains(
            "- 'Sample:Nested:Total': no property of NestedOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void BindStrictly_WhenValueCannotBeConverted_ThrowsNamingTheSection()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Nested:Count"] = "many" }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.Contains("'Sample'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BindStrictly_WhenKeysAtSeveralDepthsMapToNothing_ListsEachByItsFullPath()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Nested:Total"] = "3",
                ["Sample:Items:0:Bad"] = "1",
                ["Sample:Lookup:first:Bad"] = "1",
                ["Sample:Slots:0:Bad"] = "1",
            }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            "- 'Sample:Items:0:Bad': no property of ItemOptions takes this key",
            "- 'Sample:Lookup:first:Bad': no property of ItemOptions takes this key",
            "- 'Sample:Nested:Total': no property of NestedOptions takes this key",
            "- 'Sample:Slots:0:Bad': no property of ItemOptions takes this key",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenSetterThrows_PropagatesTheSetterException()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Port"] = "0" });

        var exception = Assert.Throws<TargetInvocationException>(() =>
            section.BindStrictly(new GuardedOptions())
        );

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Fact]
    public void BindStrictly_WhenKeysInCollectionsMap_BindsTheValues()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Items:0:Weight"] = "4",
                ["Sample:Lookup:first:Weight"] = "5",
                ["Sample:Slots:0:Weight"] = "6",
            }
        );
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        var item = Assert.Single(instance.Items);
        var slot = Assert.Single(instance.Slots);
        Assert.Equal(4, item.Weight);
        Assert.Equal(5, instance.Lookup["first"].Weight);
        Assert.Equal(6, slot.Weight);
    }

    [Fact]
    public void BindStrictly_WhenKeysDifferInCase_BindsTheValues()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:NAME"] = "acme",
                ["Sample:nested:COUNT"] = "3",
            }
        );
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        Assert.Equal("acme", instance.Name);
        Assert.Equal(3, instance.Nested.Count);
    }

    [Fact]
    public void BindStrictly_WhenValuesCannotBeConverted_ListsEachWithoutItsValue()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Nested:Count"] = "many",
                ["Sample:Items:0:Weight"] = "heavy",
            }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            "- 'Sample:Items:0:Weight': the value can't be converted to Int32",
            "- 'Sample:Nested:Count': the value can't be converted to Int32",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
        Assert.DoesNotContain("many", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("heavy", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BindStrictly_WhenValueIsForPropertyWithNoSetter_Throws()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Fixed"] = "2" });

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.EndsWith(
            "- 'Sample:Fixed': Fixed has no setter",
            exception.Message,
            StringComparison.Ordinal
        );
        Assert.Null(exception.InnerException);
    }

    [Fact]
    public void BindStrictly_WhenValueIsWhereObjectIsExpected_ThrowsWithoutTheValue()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Nested"] = "secret-value" }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.EndsWith(
            "- 'Sample:Nested': NestedOptions is bound from child keys, not a value",
            exception.Message,
            StringComparison.Ordinal
        );
        Assert.DoesNotContain("secret-value", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BindStrictly_WhenSectionHasAMismatch_ThrowsWithNoInnerException()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Nmae"] = "acme" });

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.Null(exception.InnerException);
    }

    [Theory]
    [InlineData("Sample:Nested:Count", "secret-number")]
    [InlineData("Sample:Nested", "secret-value")]
    [InlineData("Sample:Items:0:Weight", "secret-weight")]
    [InlineData("Sample:Items:0", "secret-item")]
    public void BindStrictly_WhenAValueIsAMismatch_ThrowsWithoutTheValueInToString(
        string key,
        string value
    )
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = value });

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        var text = exception.ToString();
        Assert.DoesNotContain(value, text, StringComparison.Ordinal);
    }

    [Fact]
    public void BindStrictly_WhenKeyIsConfigurationKeyName_BindsTheProperty()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:display_name"] = "Acme" }
        );
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        Assert.Equal("Acme", instance.DisplayName);
    }

    [Fact]
    public void BindStrictly_WhenKeyIsNameOfPropertyWithConfigurationKeyName_Throws()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:DisplayName"] = "Acme" }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.EndsWith(
            "- 'Sample:DisplayName': no property of SampleOptions takes this key",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void BindStrictly_WhenTypeIsBoundThroughConstructor_BindsTheValues()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Point:X"] = "1", ["Sample:Point:Y"] = "2" }
        );
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        Assert.Equal(new PointRecord(1, 2), instance.Point);
    }

    [Fact]
    public void BindStrictly_WhenTypeIsBoundThroughConstructor_ListsUnknownKey()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Point:X"] = "1", ["Sample:Point:Z"] = "3" }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.EndsWith(
            "- 'Sample:Point:Z': no property of PointRecord takes this key",
            exception.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void BindStrictly_WhenKeyIsForImmutableCollection_ListsTheKey()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Tags:0"] = "blue" });

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            "- 'Sample:Tags:0': no property of ImmutableArray<String> takes this key",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenDictionaryKeyCannotBeConverted_ListsTheKey()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Ports:80"] = "http",
                ["Sample:Ports:web"] = "https",
            }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            "- 'Sample:Ports:web': no property of Dictionary<Int32, String> takes this key",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Theory]
    [InlineData("Sample:GuardedItems:0:Port")]
    [InlineData("Sample:GuardedSlots:0:Port")]
    [InlineData("Sample:GuardedSet:0:Port")]
    [InlineData("Sample:GuardedLookup:first:Port")]
    public void BindStrictly_WhenElementSetterThrows_PropagatesTheSetterException(string key)
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = "0" });

        var exception = Assert.Throws<TargetInvocationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Theory]
    [InlineData("Sample:ThrowingItems:0:Port", "1")]
    [InlineData("Sample:ThrowingItems:0", "")]
    public void BindStrictly_WhenElementConstructorThrows_PropagatesTheBinderExceptionAroundIt(
        string key,
        string value
    )
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = value });

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        var invocation = Assert.IsType<TargetInvocationException>(exception.InnerException);
        Assert.IsType<NotSupportedException>(invocation.InnerException);
    }

    [Fact]
    public void BindStrictly_WhenSetElementsAreEqual_BindsOneElement()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Labels:0"] = "blue",
                ["Sample:Labels:1"] = "blue",
            }
        );
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        var label = Assert.Single(instance.Labels);
        Assert.Equal("blue", label);
    }

    [Fact]
    public void BindStrictly_WhenDictionaryKeysDifferOnlyInCase_BindsOneValueFromTheLastProvider()
    {
        var first = new Dictionary<string, string?> { ["Sample:Lookup:First:Weight"] = "1" };
        var second = new Dictionary<string, string?> { ["Sample:Lookup:first:Weight"] = "2" };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(first)
            .AddInMemoryCollection(second)
            .Build();
        var section = configuration.GetSection("Sample");
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        var entry = Assert.Single(instance.Lookup);
        Assert.Equal(2, entry.Value.Weight);
    }

    [Theory]
    [InlineData(
        "Sample:Shapes:0:Radius",
        "2",
        "- 'Sample:Shapes:0': IShape can't be created from configuration"
    )]
    [InlineData(
        "Sample:Shapes:0",
        "",
        "- 'Sample:Shapes:0': IShape can't be created from configuration"
    )]
    [InlineData(
        "Sample:AbstractShapes:0:Radius",
        "2",
        "- 'Sample:AbstractShapes:0': ShapeBase can't be created from configuration"
    )]
    [InlineData(
        "Sample:ShapeSet:0:Radius",
        "2",
        "- 'Sample:ShapeSet:0': IShape can't be created from configuration"
    )]
    [InlineData(
        "Sample:ShapeLookup:first:Radius",
        "2",
        "- 'Sample:ShapeLookup:first': IShape can't be created from configuration"
    )]
    [InlineData(
        "Sample:Points:0:X",
        "2",
        "- 'Sample:Points:0': PointRecord can't be created from configuration"
    )]
    [InlineData(
        "Sample:Groups:0:Shapes:0:Radius",
        "2",
        "- 'Sample:Groups:0:Shapes:0': IShape can't be created from configuration"
    )]
    public void BindStrictly_WhenElementTypeCannotBeCreated_ListsOnlyThatElement(
        string key,
        string value,
        string expectedLine
    )
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = value });

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            expectedLine,
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenElementCannotBeCreatedBesideAnUnknownKey_ListsBothInPathOrder()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Shapes:0:Radius"] = "2",
                ["Sample:Nmae"] = "acme",
            }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            "- 'Sample:Nmae': no property of SampleOptions takes this key",
            "- 'Sample:Shapes:0': IShape can't be created from configuration",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenKeysAreForASetOrDictionaryTheBinderDoesNotBind_ListsEachKey()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Codes:0"] = "1",
                ["Sample:ByGuid:6f9619ff-8b86-d011-b42d-00c04fc964ff"] = "2",
            }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            "- 'Sample:ByGuid:6f9619ff-8b86-d011-b42d-00c04fc964ff': no property of Dictionary<Guid, Int32> takes this key",
            "- 'Sample:Codes:0': no property of ISet<Int32> takes this key",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenPropertyHoldsAnArrayAsAList_ListsTheKeyWithoutItsValue()
    {
        var data = new Dictionary<string, string?> { ["Sample:Numbers:0"] = "7" };
        var section = CreateSection(data);
        var options = new HeldCollectionOptions();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(options)
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match HeldCollectionOptions:",
            "- 'Sample:Numbers:0': the held Int32[] can't be added to",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenPropertyHoldsAListItCanAddTo_BindsTheValue()
    {
        var data = new Dictionary<string, string?> { ["Sample:Added:0"] = "7" };
        var section = CreateSection(data);
        var options = new HeldCollectionOptions();

        section.BindStrictly(options);

        int[] expected = [7];
        Assert.Equal(expected, options.Added);
    }

    [Fact]
    public void BindStrictly_WhenReadOnlyListPropertyHoldsAnImmutableArray_BindsACopy()
    {
        var data = new Dictionary<string, string?> { ["Sample:Copied:0"] = "7" };
        var section = CreateSection(data);
        var options = new HeldCollectionOptions();

        section.BindStrictly(options);

        int[] expected = [1, 7];
        Assert.Equal(expected, options.Copied);
    }

    [Theory]
    [InlineData(
        "Sample:Shape:Radius",
        "- 'Sample:Shape': IShape can't be created from configuration"
    )]
    [InlineData(
        "Sample:Holder:Shape:Radius",
        "- 'Sample:Holder:Shape': IShape can't be created from configuration"
    )]
    [InlineData(
        "Sample:Holders:0:Inner:Shape:Radius",
        "- 'Sample:Holders:0:Inner:Shape': IShape can't be created from configuration"
    )]
    public void BindStrictly_WhenPropertyTypeCannotBeCreated_ListsOnlyThatProperty(
        string key,
        string expectedLine
    )
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = "2" });

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            expectedLine,
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenPropertyCannotBeCreatedBesideAnUnknownKey_ListsBothInPathOrder()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Shape:Radius"] = "2",
                ["Sample:Nmae"] = "acme",
            }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            "- 'Sample:Nmae': no property of SampleOptions takes this key",
            "- 'Sample:Shape': IShape can't be created from configuration",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenPropertyOfAnInterfaceTypeHoldsAValue_BindsOntoIt()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Holder:Held:Radius"] = "3" }
        );
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        Assert.Equal(3, instance.Holder.Held.Radius);
    }

    [Fact]
    public void BindStrictly_WhenPropertyHoldsAValueOfADerivedType_BindsTheKeyItsTypeTakes()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Holder:Held:Color"] = "red" }
        );
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        var circle = Assert.IsType<CircleShape>(instance.Holder.Held);
        Assert.Equal("red", circle.Color);
    }

    [Fact]
    public void BindStrictly_WhenPropertyWithNoSetterHoldsNoObject_ListsTheProperty()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Absent:Held:Radius"] = "3" }
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match SampleOptions:",
            "- 'Sample:Absent': Absent has no setter",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenPropertyHoldsAnObject_ListsAKeyForItsPropertyWithNoSetter()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Held:Size"] = "5" });
        var required = new SizeRecord(1);
        var instance = new HeldRecordOptions { Required = required };

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(instance)
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match HeldRecordOptions:",
            "- 'Sample:Held:Size': Size has no setter",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenPropertyHoldsNoObject_BindsTheConstructorParameter()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Missing:Size"] = "5" }
        );
        var required = new SizeRecord(1);
        var instance = new HeldRecordOptions { Required = required };

        section.BindStrictly(instance);

        Assert.Equal(5, instance.Missing?.Size);
    }

    [Fact]
    public void BindStrictly_WhenObjectBoundThroughItsConstructorHoldsAnArrayAsAList_ListsTheKey()
    {
        var data = new Dictionary<string, string?>
        {
            ["Sample:Tagged:Count"] = "2",
            ["Sample:Tagged:Tags:0"] = "7",
        };
        var section = CreateSection(data);
        var options = new TaggedRecordOptions();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(options)
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match TaggedRecordOptions:",
            "- 'Sample:Tagged:Tags:0': the held Int32[] can't be added to",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenObjectBoundThroughItsConstructorHoldsAListItCanAddTo_BindsTheValue()
    {
        var data = new Dictionary<string, string?>
        {
            ["Sample:Tagged:Count"] = "2",
            ["Sample:Tagged:Added:0"] = "7",
        };
        var section = CreateSection(data);
        var options = new TaggedRecordOptions();

        section.BindStrictly(options);

        var tagged = Assert.IsType<TaggedRecord>(options.Tagged);
        int[] expected = [7];
        Assert.Equal(expected, tagged.Added);
    }

    [Fact]
    public void BindStrictly_WhenPropertyConstructorThrows_PropagatesTheConstructorException()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:ThrowingPoint:X"] = "1" }
        );

        var exception = Assert.Throws<TargetInvocationException>(() =>
            section.BindStrictly(new SampleOptions())
        );

        Assert.IsType<NotSupportedException>(exception.InnerException);
    }

    [Fact]
    public void BindStrictly_WhenPropertyGetterThrows_PropagatesTheGetterException()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Shape:Radius"] = "2" }
        );

        var exception = Assert.Throws<TargetInvocationException>(() =>
            section.BindStrictly(new BrokenOptions())
        );

        Assert.IsType<NotSupportedException>(exception.InnerException);
    }

    [Fact]
    public void BindStrictly_WhenDictionaryValueIsAnEmptyArray_ListsNothing()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Arrays:first"] = "" }
        );
        var instance = new SampleOptions();

        section.BindStrictly(instance);

        Assert.Empty(instance.Arrays);
    }

    [Theory]
    [InlineData("Sample:Sizes:a:Size", "Size has no setter")]
    [InlineData("Sample:Lookup:a:0", "the held Int32[] can't be added to")]
    public void BindStrictly_WhenKeyUnderAValueADictionaryHoldsIsDropped_ListsTheKey(
        string key,
        string reason
    )
    {
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var options = new HeldEntryOptions();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(options)
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match HeldEntryOptions:",
            $"- '{key}': {reason}",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenDictionaryHoldsAnInterfaceValue_BindsOntoIt()
    {
        var data = new Dictionary<string, string?> { ["Sample:Shapes:a:Radius"] = "5" };
        var section = CreateSection(data);
        var options = new HeldEntryOptions();

        section.BindStrictly(options);

        var shape = options.Shapes["a"];
        Assert.Equal(5, shape.Radius);
    }

    [Fact]
    public void BindStrictly_WhenReadOnlyDictionaryHoldsTheKey_BindsOntoTheHeldValue()
    {
        var data = new Dictionary<string, string?> { ["Sample:Shapes:a:Radius"] = "5" };
        var section = CreateSection(data);
        var options = new ReadOnlyEntryOptions();

        section.BindStrictly(options);

        var shape = options.Shapes["a"];
        Assert.Equal(5, shape.Radius);
    }

    [Fact]
    public void BindStrictly_WhenSetterOfAValueItsConstructorKeysCannotCreateThrows_PropagatesTheSetterException()
    {
        var data = new Dictionary<string, string?> { ["Sample:Endpoints:a:Port"] = "0" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        var exception = Assert.Throws<TargetInvocationException>(() =>
            section.BindStrictly(options)
        );

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Fact]
    public void BindStrictly_WhenValueItsConstructorKeysCannotCreateTakesTheKey_BindsOntoIt()
    {
        var data = new Dictionary<string, string?> { ["Sample:Endpoints:a:Port"] = "5" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        section.BindStrictly(options);

        var port = options.Endpoints["a"].Port;
        Assert.Equal(5, port);
    }

    [Fact]
    public void BindStrictly_WhenHeldValueCannotBeCopied_ListsItsKey()
    {
        var data = new Dictionary<string, string?> { ["Sample:Endpoints:a:Shared:Radius"] = "2" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(options)
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match EndpointOptions:",
            "- 'Sample:Endpoints:a': the held EndpointRecord can't be copied to check its keys",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void BindStrictly_WhenSetterUnderAParameterOfAValueItsConstructorKeysCannotCreateThrows_PropagatesTheSetterException()
    {
        var data = new Dictionary<string, string?> { ["Sample:Links:a:Guard:Port"] = "0" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        var exception = Assert.Throws<TargetInvocationException>(() =>
            section.BindStrictly(options)
        );

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Fact]
    public void BindStrictly_WhenKeyBindsUnderAParameterOfAValueItsConstructorKeysCannotCreate_BindsOntoItsObject()
    {
        var data = new Dictionary<string, string?> { ["Sample:Links:a:Guard:Port"] = "5" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        section.BindStrictly(options);

        var port = options.Links["a"].Guard.Port;
        Assert.Equal(5, port);
    }

    [Fact]
    public void BindStrictly_WhenKeyBindsUnderAnArrayAParameterOfAValueTakes_BindsItOntoANewArray()
    {
        var data = new Dictionary<string, string?> { ["Sample:Hosted:a:Hosts:0"] = "k" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        section.BindStrictly(options);

        var hosts = options.Hosted["a"].Hosts;
        Assert.Equal(["z", "k"], hosts);
    }

    [Fact]
    public void BindStrictly_WhenPropertyWithNoSetterOfTypeObjectHoldsAnObject_BindsOntoIt()
    {
        var data = new Dictionary<string, string?> { ["Sample:Value:Radius"] = "2" };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        section.BindStrictly(options);

        var circle = Assert.IsType<CircleShape>(options.Value);
        Assert.Equal(2, circle.Radius);
    }

    [Fact]
    public void BindStrictly_WhenKeyOfATypeConvertedFromAStringHasAValue_ConvertsIt()
    {
        var data = new Dictionary<string, string?> { ["Sample:Held"] = "3" };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        section.BindStrictly(options);

        var size = options.Held.Size;
        Assert.Equal(3, size);
    }

    [Fact]
    public void BindStrictly_WhenKeyHasAValueAndChildKeys_ListsTheKey()
    {
        var data = new Dictionary<string, string?>
        {
            ["Sample:Boxes:a"] = "x",
            ["Sample:Boxes:a:Port"] = "0",
        };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.BindStrictly(options)
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match HeldObjectOptions:",
            "- 'Sample:Boxes:a': Object is bound from a value, not child keys",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    #endregion

    #region ThrowOnUnknownChildren Tests

    [Fact]
    public void ThrowOnUnknownChildren_WhenSectionIsNull_Throws()
    {
        string[] allowedKeys = ["Mail"];

        var exception = Assert.Throws<ArgumentNullException>(() =>
            StrictConfigurationBindingExtensions.ThrowOnUnknownChildren(null!, allowedKeys)
        );

        Assert.Equal("section", exception.ParamName);
    }

    [Fact]
    public void ThrowOnUnknownChildren_WhenAllowedKeysIsNull_Throws()
    {
        var section = CreateSection([]);

        var exception = Assert.Throws<ArgumentNullException>(() =>
            section.ThrowOnUnknownChildren(null!)
        );

        Assert.Equal("allowedKeys", exception.ParamName);
    }

    [Fact]
    public void ThrowOnUnknownChildren_WhenEveryChildIsAllowed_DoesNotThrow()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Mail:Host"] = "smtp.example.com",
                ["Sample:queue:Size"] = "3",
            }
        );
        string[] allowedKeys = ["Mail", "Queue"];

        var exception = Record.Exception(() => section.ThrowOnUnknownChildren(allowedKeys));

        Assert.Null(exception);
    }

    [Fact]
    public void ThrowOnUnknownChildren_WhenChildrenAreNotAllowed_ListsEachByItsFullPath()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Mail:Host"] = "smtp.example.com",
                ["Sample:Qeue:Size"] = "3",
                ["Sample:Extra"] = "secret",
            }
        );
        string[] allowedKeys = ["Mail", "Queue"];

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.ThrowOnUnknownChildren(allowedKeys)
        );

        string[] expectedLines =
        [
            "The configuration section 'Sample' has keys that no options type takes:",
            "- 'Sample:Extra'",
            "- 'Sample:Qeue'",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public void ThrowOnUnknownChildren_WhenAChildIsNotAllowed_ThrowsWithoutItsValueInToString()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Extra"] = "secret-extra" }
        );
        string[] allowedKeys = ["Mail"];

        var exception = Assert.Throws<InvalidOperationException>(() =>
            section.ThrowOnUnknownChildren(allowedKeys)
        );

        var text = exception.ToString();
        Assert.DoesNotContain("secret-extra", text, StringComparison.Ordinal);
    }

    #endregion

    private static IConfigurationSection CreateSection(Dictionary<string, string?> data)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        return configuration.GetSection("Sample");
    }

    private sealed class SampleOptions
    {
        public string Name { get; set; } = "default";

        public int Fixed { get; } = 1;

        [ConfigurationKeyName("display_name")]
        public string DisplayName { get; set; } = "";

        public NestedOptions Nested { get; set; } = new();

        public List<ItemOptions> Items { get; set; } = [];

        public Dictionary<string, ItemOptions> Lookup { get; set; } = [];

        public ItemOptions[] Slots { get; set; } = [];

        public PointRecord? Point { get; set; }

        public ImmutableArray<string> Tags { get; set; } = [];

        public Dictionary<int, string> Ports { get; set; } = [];

        public List<GuardedOptions> GuardedItems { get; set; } = [];

        public GuardedOptions[] GuardedSlots { get; set; } = [];

        public HashSet<GuardedOptions> GuardedSet { get; set; } = [];

        public Dictionary<string, GuardedOptions> GuardedLookup { get; set; } = [];

        public List<ThrowingOptions> ThrowingItems { get; set; } = [];

        public List<IShape> Shapes { get; set; } = [];

        public ShapeBase[] AbstractShapes { get; set; } = [];

        public HashSet<IShape> ShapeSet { get; set; } = [];

        public Dictionary<string, IShape> ShapeLookup { get; set; } = [];

        public List<PointRecord> Points { get; set; } = [];

        public List<GroupOptions> Groups { get; set; } = [];

        public ISet<int>? Codes { get; set; }

        public Dictionary<Guid, int> ByGuid { get; set; } = [];

        public HashSet<string> Labels { get; set; } = [];

        public Dictionary<string, string[]> Arrays { get; set; } = [];

        public IShape? Shape { get; set; }

        public ShapeHolder Holder { get; set; } = new();

        public ShapeHolder? Absent { get; }

        public List<HolderGroup> Holders { get; set; } = [];

        public ThrowingPoint? ThrowingPoint { get; set; }
    }

    private sealed class NestedOptions
    {
        public int Count { get; set; }
    }

    private sealed class ItemOptions
    {
        public int Weight { get; set; }
    }

    private sealed class GroupOptions
    {
        public List<IShape> Shapes { get; set; } = [];
    }

    private sealed class HolderGroup
    {
        public ShapeHolder? Inner { get; set; }
    }

    private sealed class ThrowingPoint
    {
        public ThrowingPoint(int x) =>
            throw new NotSupportedException($"The point {x} can't be made.");

        public int X { get; }
    }

    private sealed class BrokenOptions
    {
        public IShape? Shape
        {
            get => throw new NotSupportedException("The getter fails.");
            // The value is dropped: only the getter matters to the test.
            set => _ = value;
        }
    }
}
