// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class ConfigurationMismatchFinderTests
{
    #region Find Tests

    [Fact]
    public void Find_WhenEveryKeyMaps_ReturnsNone()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Count"] = "3",
                ["Sample:Limit"] = "",
                ["Sample:Data"] = "AQID",
                ["Sample:Nested:Count"] = "4",
                ["Sample:Items:0:Count"] = "6",
            }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new SampleOptions());

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenSectionIsAbsent_ReturnsNone()
    {
        var section = CreateSection([]);

        var mismatches = ConfigurationMismatchFinder.Find(section, new SampleOptions());

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenSectionHasMismatches_ReturnsEachWithItsPathAndReason()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Bad"] = "1",
                ["Sample:Count"] = "many",
                ["Sample:Limit"] = "lots",
                ["Sample:Data"] = "not base64!",
                ["Sample:Nested"] = "a",
                ["Sample:Items:0:Bad"] = "1",
                ["Sample:Name:Bad"] = "1",
            }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new SampleOptions());

        ConfigurationMismatch[] expected =
        [
            new("Sample:Bad", "no property of SampleOptions takes this key"),
            new("Sample:Count", "the value can't be converted to Int32"),
            new("Sample:Data", "the value can't be converted to Byte[]"),
            new("Sample:Items:0:Bad", "no property of NestedOptions takes this key"),
            new("Sample:Limit", "the value can't be converted to Int32?"),
            new("Sample:Name:Bad", "no property of String takes this key"),
            new("Sample:Nested", "NestedOptions is bound from child keys, not a value"),
        ];
        var ordered = mismatches.OrderBy(mismatch => mismatch.Path, StringComparer.Ordinal);
        Assert.Equal(expected, ordered);
    }

    [Fact]
    public void Find_WhenKeysAreForPropertiesWithNoSetter_ReturnsThoseTheBinderCannotTake()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Fixed"] = "2",
                ["Sample:Codes:0"] = "x",
                ["Sample:Nested:Count"] = "5",
                ["Sample:Nested:Bad"] = "1",
                ["Sample:Items:0:Count"] = "6",
            }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new ReadOnlyOptions());

        ConfigurationMismatch[] expected =
        [
            new("Sample:Codes", "Codes has no setter"),
            new("Sample:Fixed", "Fixed has no setter"),
            new("Sample:Nested:Bad", "no property of NestedOptions takes this key"),
        ];
        var ordered = mismatches.OrderBy(mismatch => mismatch.Path, StringComparer.Ordinal);
        Assert.Equal(expected, ordered);
    }

    [Fact]
    public void Find_WhenKeysAreForCollectionsThatRejectAdd_ReturnsEachKey()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Tags:0"] = "a",
                ["Sample:Tags:1"] = "b",
                ["Sample:Names:0"] = "c",
            }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new CollectionOptions());

        ConfigurationMismatch[] expected =
        [
            new("Sample:Names:0", "no property of ImmutableList<String> takes this key"),
            new("Sample:Tags:0", "no property of ImmutableArray<String> takes this key"),
            new("Sample:Tags:1", "no property of ImmutableArray<String> takes this key"),
        ];
        var ordered = mismatches.OrderBy(mismatch => mismatch.Path, StringComparer.Ordinal);
        Assert.Equal(expected, ordered);
    }

    [Fact]
    public void Find_WhenDictionaryKeysCannotBeConverted_ReturnsEachKey()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Ports:80"] = "http",
                ["Sample:Ports:web"] = "https",
                ["Sample:Days:monday:Count"] = "1",
                ["Sample:Days:someday:Count"] = "2",
            }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new CollectionOptions());

        ConfigurationMismatch[] expected =
        [
            new(
                "Sample:Days:someday",
                "no property of Dictionary<DayOfWeek, NestedOptions> takes this key"
            ),
            new("Sample:Ports:web", "no property of Dictionary<Int32, String> takes this key"),
        ];
        var ordered = mismatches.OrderBy(mismatch => mismatch.Path, StringComparer.Ordinal);
        Assert.Equal(expected, ordered);
    }

    [Fact]
    public void Find_WhenKeysAreForSetsOrDictionariesTheBinderDoesNotBind_ReturnsEachKey()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Codes:0"] = "1",
                ["Sample:Flags:0"] = "2",
                ["Sample:ByGuid:6f9619ff-8b86-d011-b42d-00c04fc964ff"] = "3",
            }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new UnboundOptions());

        ConfigurationMismatch[] expected =
        [
            new(
                "Sample:ByGuid:6f9619ff-8b86-d011-b42d-00c04fc964ff",
                "no property of Dictionary<Guid, Int32> takes this key"
            ),
            new("Sample:Codes:0", "no property of ISet<Int32> takes this key"),
            new("Sample:Flags:0", "no property of IReadOnlySet<Int32> takes this key"),
        ];
        var ordered = mismatches.OrderBy(mismatch => mismatch.Path, StringComparer.Ordinal);
        Assert.Equal(expected, ordered);
    }

    [Theory]
    [InlineData("Sample:Numbers:0", "Int32[]")]
    [InlineData("Sample:Fixed:0", "Int32[]")]
    [InlineData("Sample:Counts:0", "ReadOnlyCollection<Int32>")]
    [InlineData("Sample:Immutable:0", "ImmutableArray<Int32>")]
    [InlineData("Sample:Wrapped:0", "Collection<Int32>")]
    [InlineData("Sample:Tags:0", "ReadOnlySet<String>")]
    [InlineData("Sample:Ports:web", "ReadOnlyDictionary<String, Int32>")]
    public void Find_WhenPropertyHoldsACollectionThatCannotBeAddedTo_ReturnsTheKey(
        string key,
        string heldTypeName
    )
    {
        var data = new Dictionary<string, string?> { [key] = "1" };
        var section = CreateSection(data);
        var options = new HeldCollectionOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(key, $"the held {heldTypeName} can't be added to");
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Nested:Numbers:0")]
    [InlineData("Sample:Items:0:Numbers:0")]
    public void Find_WhenPropertyAtDepthHoldsACollectionThatCannotBeAddedTo_ReturnsTheKey(
        string key
    )
    {
        var data = new Dictionary<string, string?> { [key] = "1" };
        var section = CreateSection(data);
        var holder = new HeldCollectionHolder();

        var mismatches = ConfigurationMismatchFinder.Find(section, holder);

        var expected = new ConfigurationMismatch(key, "the held Int32[] can't be added to");
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Added:0")]
    [InlineData("Sample:Missing:0")]
    [InlineData("Sample:Copied:0")]
    [InlineData("Sample:Labels:0")]
    [InlineData("Sample:Limits:web")]
    public void Find_WhenPropertyHoldsACollectionTheBinderCanAddTo_ReturnsNone(string key)
    {
        var data = new Dictionary<string, string?> { [key] = "1" };
        var section = CreateSection(data);
        var options = new HeldCollectionOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Nested:Added:0")]
    [InlineData("Sample:Items:0:Added:0")]
    public void Find_WhenPropertyAtDepthHoldsACollectionTheBinderCanAddTo_ReturnsNone(string key)
    {
        var data = new Dictionary<string, string?> { [key] = "1" };
        var section = CreateSection(data);
        var holder = new HeldCollectionHolder();

        var mismatches = ConfigurationMismatchFinder.Find(section, holder);

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenSetOfIntegersHoldsASet_ReturnsTheKey()
    {
        var data = new Dictionary<string, string?> { ["Sample:Codes:0"] = "1" };
        var section = CreateSection(data);
        var options = new HeldCollectionOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            "Sample:Codes:0",
            "no property of ISet<Int32> takes this key"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Fact]
    public void Find_WhenObjectPropertyHoldsAList_ReturnsTheKey()
    {
        var data = new Dictionary<string, string?> { ["Sample:Boxed:0"] = "1" };
        var section = CreateSection(data);
        var options = new HeldCollectionOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            "Sample:Boxed:0",
            "no property of List<Int32> takes this key"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Fact]
    public void Find_WhenBoundInstanceIsAnArray_ReturnsEachKey()
    {
        var data = new Dictionary<string, string?> { ["Sample:0"] = "1", ["Sample:1"] = "2" };
        var section = CreateSection(data);
        int[] numbers = [1];

        var mismatches = ConfigurationMismatchFinder.Find(section, numbers);

        ConfigurationMismatch[] expected =
        [
            new("Sample:0", "the held Int32[] can't be added to"),
            new("Sample:1", "the held Int32[] can't be added to"),
        ];
        var ordered = mismatches.OrderBy(mismatch => mismatch.Path, StringComparer.Ordinal);
        Assert.Equal(expected, ordered);
    }

    [Fact]
    public void Find_WhenHeldCollectionIsReadOnlyThrows_PropagatesInsideATargetInvocationException()
    {
        var data = new Dictionary<string, string?> { ["Sample:Items:0"] = "1" };
        var section = CreateSection(data);
        var options = new ThrowingHeldCollectionOptions();

        var exception = Assert.Throws<TargetInvocationException>(() =>
            ConfigurationMismatchFinder.Find(section, options)
        );

        var inner = Assert.IsType<NotSupportedException>(exception.InnerException);
        Assert.Equal("The collection fails.", inner.Message);
    }

    [Fact]
    public void Find_WhenElementTypeCannotBeCreated_ReturnsTheElement()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Shapes:0:Radius"] = "2" }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new ShapeOptions());

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(
            new ConfigurationMismatch(
                "Sample:Shapes:0",
                "IShape can't be created from configuration"
            ),
            mismatch
        );
    }

    [Fact]
    public void Find_WhenElementHoldsAMismatch_ReturnsOnlyThatMismatch()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Shapes:0:Bad"] = "1" }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new ShapeOptions());

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(
            new ConfigurationMismatch(
                "Sample:Shapes:0:Bad",
                "no property of IShape takes this key"
            ),
            mismatch
        );
    }

    [Fact]
    public void Find_WhenElementValueIsEmptyForAnInteger_ReturnsOnlyTheConversionMismatch()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Counts:0"] = "" });

        var mismatches = ConfigurationMismatchFinder.Find(section, new CountOptions());

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(
            new ConfigurationMismatch("Sample:Counts:0", "the value can't be converted to Int32"),
            mismatch
        );
    }

    [Theory]
    [InlineData("Sample:Shape:Radius", "Sample:Shape", "IShape")]
    [InlineData("Sample:Base:Radius", "Sample:Base", "ShapeBase")]
    [InlineData("Sample:Hidden:Radius", "Sample:Hidden", "HiddenShape")]
    [InlineData("Sample:Point:X", "Sample:Point", "PointRecord")]
    [InlineData("Sample:Nested:Shape:Radius", "Sample:Nested:Shape", "IShape")]
    [InlineData("Sample:Missing:Shape:Radius", "Sample:Missing:Shape", "IShape")]
    [InlineData("Sample:Items:0:Shape:Radius", "Sample:Items:0:Shape", "IShape")]
    [InlineData("Sample:Plain:Shape:Radius", "Sample:Plain:Shape", "IShape")]
    [InlineData("Sample:Optional:Shape:Radius", "Sample:Optional:Shape", "IShape")]
    [InlineData("Sample:Param:Shape:Radius", "Sample:Param:Shape", "IShape")]
    public void Find_WhenPropertyTypeCannotBeCreated_ReturnsTheProperty(
        string key,
        string expectedPath,
        string typeName
    )
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = "2" });

        var mismatches = ConfigurationMismatchFinder.Find(section, new PropertyOptions());

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(
            new ConfigurationMismatch(
                expectedPath,
                $"{typeName} can't be created from configuration"
            ),
            mismatch
        );
    }

    [Theory]
    [InlineData("Sample:Held:Radius")]
    [InlineData("Sample:Nested:Held:Radius")]
    [InlineData("Sample:Missing:Held:Radius")]
    [InlineData("Sample:Fixed:Shape:Radius")]
    public void Find_WhenPropertyHoldsAValue_ReturnsNone(string key)
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = "2" });

        var mismatches = ConfigurationMismatchFinder.Find(section, new PropertyOptions());

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Held:Color")]
    [InlineData("Sample:Nested:Held:Color")]
    [InlineData("Sample:Missing:Held:Color")]
    [InlineData("Sample:FixedShape:Color")]
    [InlineData("Sample:BaseHeld:Extra")]
    [InlineData("Sample:ObjectHeld:Color")]
    public void Find_WhenPropertyHoldsAValueOfADerivedType_ReturnsNone(string key)
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = "red" });

        var mismatches = ConfigurationMismatchFinder.Find(section, new PropertyOptions());

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenPropertyHoldsAValueOfADerivedType_ReturnsAKeyItsTypeDoesNotTake()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Held:Bad"] = "1" });

        var mismatches = ConfigurationMismatchFinder.Find(section, new PropertyOptions());

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(
            new ConfigurationMismatch(
                "Sample:Held:Bad",
                "no property of CircleShape takes this key"
            ),
            mismatch
        );
    }

    [Fact]
    public void Find_WhenPropertyTypeIsBoundThroughItsConstructor_ReturnsNone()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Point:X"] = "1", ["Sample:Point:Y"] = "2" }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new PropertyOptions());

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenPropertyValueIsEmpty_ReturnsNone()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Shape"] = "" });

        var mismatches = ConfigurationMismatchFinder.Find(section, new PropertyOptions());

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenPropertyHoldsAMismatch_ReturnsOnlyThatMismatch()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Shape:Bad"] = "1" });

        var mismatches = ConfigurationMismatchFinder.Find(section, new PropertyOptions());

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(
            new ConfigurationMismatch("Sample:Shape:Bad", "no property of IShape takes this key"),
            mismatch
        );
    }

    [Fact]
    public void Find_WhenPropertyWithNoSetterHoldsNoObject_ReturnsTheProperty()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Absent:Held:Radius"] = "2" }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new PropertyOptions());

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(new ConfigurationMismatch("Sample:Absent", "Absent has no setter"), mismatch);
    }

    [Fact]
    public void Find_WhenTypeBoundThroughItsConstructorHasAPropertyThatCannotBeCreated_ReturnsTheProperty()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Wrapper:Size"] = "1",
                ["Sample:Wrapper:Shape:Radius"] = "2",
            }
        );

        var mismatches = ConfigurationMismatchFinder.Find(section, new PropertyOptions());

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(
            new ConfigurationMismatch(
                "Sample:Wrapper:Shape",
                "IShape can't be created from configuration"
            ),
            mismatch
        );
    }

    [Theory]
    [InlineData("Sample:Held:Size")]
    [InlineData("Sample:Annotated:Size")]
    [InlineData("Sample:Initialized:Size")]
    [InlineData("Sample:Required:Size")]
    [InlineData("Sample:Derived:Size")]
    [InlineData("Sample:Nested:Held:Size")]
    [InlineData("Sample:Items:0:Held:Size")]
    public void Find_WhenPropertyHoldsAnObject_ReturnsAKeyForItsPropertyWithNoSetter(string key)
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = "5" });
        var required = new SizeRecord(1);
        var options = new HeldRecordOptions { Required = required };

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(new ConfigurationMismatch(key, "Size has no setter"), mismatch);
    }

    [Theory]
    [InlineData("Sample:Missing:Size")]
    [InlineData("Sample:Nested:Missing:Size")]
    [InlineData("Sample:Items:0:Missing:Size")]
    public void Find_WhenPropertyHoldsNoObject_ReturnsNoneForAConstructorParameter(string key)
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = "5" });
        var required = new SizeRecord(1);
        var options = new HeldRecordOptions { Required = required };

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Wrapper")]
    [InlineData("Sample:Wrappers:0")]
    public void Find_WhenObjectBoundThroughItsConstructorHoldsAnObject_ReturnsAKeyForItsPropertyWithNoSetter(
        string prefix
    )
    {
        var countKey = $"{prefix}:Count";
        var sizeKey = $"{prefix}:Held:Size";
        var section = CreateSection(
            new Dictionary<string, string?> { [countKey] = "2", [sizeKey] = "5" }
        );
        var required = new SizeRecord(1);
        var options = new HeldRecordOptions { Required = required };

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(new ConfigurationMismatch(sizeKey, "Size has no setter"), mismatch);
    }

    [Fact]
    public void Find_WhenObjectBoundThroughItsConstructorCannotBeCreated_ReturnsOnlyTheKeyThatStopsIt()
    {
        var section = CreateSection(
            new Dictionary<string, string?>
            {
                ["Sample:Wrapper:Count"] = "many",
                ["Sample:Wrapper:Held:Size"] = "5",
            }
        );
        var required = new SizeRecord(1);
        var options = new HeldRecordOptions { Required = required };

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(
            new ConfigurationMismatch(
                "Sample:Wrapper:Count",
                "the value can't be converted to Int32"
            ),
            mismatch
        );
    }

    [Theory]
    [InlineData("Sample:FixedCounter:Count", "Sample:FixedCounter", "FixedCounter")]
    [InlineData("Sample:OptionalCounter:Count", "Sample:OptionalCounter", "OptionalCounter")]
    public void Find_WhenPropertyWithNoSetterHoldsAValueType_ReturnsTheProperty(
        string key,
        string expectedPath,
        string name
    )
    {
        var section = CreateSection(new Dictionary<string, string?> { [key] = "5" });
        var required = new SizeRecord(1);
        var options = new HeldRecordOptions { Required = required };

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(new ConfigurationMismatch(expectedPath, $"{name} has no setter"), mismatch);
    }

    [Fact]
    public void Find_WhenPropertyWithASetterHoldsAValueType_ReturnsNone()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Counter:Count"] = "5" }
        );
        var required = new SizeRecord(1);
        var options = new HeldRecordOptions { Required = required };

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Tagged")]
    [InlineData("Sample:Nested:Tagged")]
    [InlineData("Sample:Items:0")]
    [InlineData("Sample:Wrapper:Inner")]
    public void Find_WhenObjectBoundThroughItsConstructorHoldsACollectionThatCannotBeAddedTo_ReturnsTheKey(
        string prefix
    )
    {
        var countKey = $"{prefix}:Count";
        var tagKey = $"{prefix}:Tags:0";
        var data = new Dictionary<string, string?> { [countKey] = "2", [tagKey] = "5" };
        var section = CreateSection(data);
        var options = new TaggedRecordOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(tagKey, "the held Int32[] can't be added to");
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Tagged", "Added")]
    [InlineData("Sample:Tagged", "Missing")]
    [InlineData("Sample:Nested:Tagged", "Added")]
    [InlineData("Sample:Items:0", "Missing")]
    [InlineData("Sample:Wrapper:Inner", "Added")]
    public void Find_WhenObjectBoundThroughItsConstructorHoldsACollectionTheBinderCanAddTo_ReturnsNone(
        string prefix,
        string name
    )
    {
        var countKey = $"{prefix}:Count";
        var elementKey = $"{prefix}:{name}:0";
        var data = new Dictionary<string, string?> { [countKey] = "2", [elementKey] = "5" };
        var section = CreateSection(data);
        var options = new TaggedRecordOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenObjectHoldingACollectionCannotBeCreated_ReturnsOnlyTheKeyThatStopsIt()
    {
        var data = new Dictionary<string, string?>
        {
            ["Sample:Tagged:Count"] = "many",
            ["Sample:Tagged:Tags:0"] = "5",
        };
        var section = CreateSection(data);
        var options = new TaggedRecordOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            "Sample:Tagged:Count",
            "the value can't be converted to Int32"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Held")]
    [InlineData("Sample:Items:0")]
    public void Find_WhenDictionaryHoldsAnObject_ReturnsAKeyForItsPropertyWithNoSetter(
        string prefix
    )
    {
        var key = $"{prefix}:Sizes:a:Size";
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var holder = new HeldEntryHolder();

        var mismatches = ConfigurationMismatchFinder.Find(section, holder);

        var expected = new ConfigurationMismatch(key, "Size has no setter");
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Held")]
    [InlineData("Sample:Items:0")]
    public void Find_WhenDictionaryHoldsAnInterfaceValue_ReturnsNone(string prefix)
    {
        var key = $"{prefix}:Shapes:a:Color";
        var data = new Dictionary<string, string?> { [key] = "red" };
        var section = CreateSection(data);
        var holder = new HeldEntryHolder();

        var mismatches = ConfigurationMismatchFinder.Find(section, holder);

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Held")]
    [InlineData("Sample:Items:0")]
    public void Find_WhenDictionaryDoesNotHoldTheKey_ReturnsAValueTheBinderCannotCreate(
        string prefix
    )
    {
        var key = $"{prefix}:Shapes:b:Radius";
        var data = new Dictionary<string, string?> { [key] = "2" };
        var section = CreateSection(data);
        var holder = new HeldEntryHolder();

        var mismatches = ConfigurationMismatchFinder.Find(section, holder);

        var expectedPath = $"{prefix}:Shapes:b";
        var expected = new ConfigurationMismatch(
            expectedPath,
            "IShape can't be created from configuration"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Held")]
    [InlineData("Sample:Items:0")]
    public void Find_WhenDictionaryHoldsACollectionThatCannotBeAddedTo_ReturnsTheKey(string prefix)
    {
        var key = $"{prefix}:Lookup:a:0";
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var holder = new HeldEntryHolder();

        var mismatches = ConfigurationMismatchFinder.Find(section, holder);

        var expected = new ConfigurationMismatch(key, "the held Int32[] can't be added to");
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Held")]
    [InlineData("Sample:Items:0")]
    public void Find_WhenDictionaryHoldsACollectionThatCanBeAddedTo_ReturnsNone(string prefix)
    {
        var key = $"{prefix}:Lookup:list:0";
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var holder = new HeldEntryHolder();

        var mismatches = ConfigurationMismatchFinder.Find(section, holder);

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Held")]
    [InlineData("Sample:Items:0")]
    public void Find_WhenDictionaryOfCollectionsDoesNotHoldTheKey_ReturnsNone(string prefix)
    {
        var key = $"{prefix}:Lookup:b:0";
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var holder = new HeldEntryHolder();

        var mismatches = ConfigurationMismatchFinder.Find(section, holder);

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Days:monday:Size")]
    [InlineData("Sample:AnyCase:a:Size")]
    [InlineData("Sample:Groups:a:b:Size")]
    public void Find_WhenDictionaryFindsAnObjectUnderTheKey_ReturnsAKeyForItsPropertyWithNoSetter(
        string key
    )
    {
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var options = new HeldEntryOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(key, "Size has no setter");
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Counters:a:Count")]
    [InlineData("Sample:Sizes:A:Size")]
    [InlineData("Sample:Groups:a:c:Size")]
    [InlineData("Sample:Guarded:a:Port")]
    public void Find_WhenDictionaryTakesTheKey_ReturnsNone(string key)
    {
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var options = new HeldEntryOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenDictionaryHoldsNull_ReturnsAValueTheBinderCannotCreate()
    {
        var data = new Dictionary<string, string?> { ["Sample:Empty:a:Radius"] = "2" };
        var section = CreateSection(data);
        var options = new HeldEntryOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            "Sample:Empty:a",
            "IShape can't be created from configuration"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Fact]
    public void Find_WhenSetterOfADictionaryValueThrows_PropagatesInsideATargetInvocationException()
    {
        var data = new Dictionary<string, string?> { ["Sample:Guarded:a:Port"] = "0" };
        var section = CreateSection(data);
        var options = new HeldEntryOptions();

        var exception = Assert.Throws<TargetInvocationException>(() =>
            ConfigurationMismatchFinder.Find(section, options)
        );

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Fact]
    public void Find_WhenDictionaryHoldsAnObject_LeavesTheHeldValueUnchanged()
    {
        var data = new Dictionary<string, string?> { ["Sample:Guarded:a:Port"] = "5" };
        var section = CreateSection(data);
        var options = new HeldEntryOptions();

        // Only the options are asserted here; the tests above assert the mismatches.
        _ = ConfigurationMismatchFinder.Find(section, options);

        var held = options.Guarded["a"];
        Assert.Equal(1, held.Port);
    }

    [Fact]
    public void Find_WhenDictionaryDoesNotHoldTheKey_LeavesTheDictionaryUnchanged()
    {
        var data = new Dictionary<string, string?> { ["Sample:Guarded:b:Port"] = "5" };
        var section = CreateSection(data);
        var options = new HeldEntryOptions();

        // Only the options are asserted here; the tests above assert the mismatches.
        _ = ConfigurationMismatchFinder.Find(section, options);

        Assert.Single(options.Guarded);
    }

    [Fact]
    public void Find_WhenDictionaryTryGetValueThrows_PropagatesInsideATargetInvocationException()
    {
        var data = new Dictionary<string, string?> { ["Sample:Shapes:a:Radius"] = "2" };
        var section = CreateSection(data);
        var options = new ThrowingLookupOptions();

        var exception = Assert.Throws<TargetInvocationException>(() =>
            ConfigurationMismatchFinder.Find(section, options)
        );

        var inner = Assert.IsType<NotSupportedException>(exception.InnerException);
        Assert.Equal("The lookup fails.", inner.Message);
    }

    [Theory]
    [InlineData("Sample:Shapes:a:Radius")]
    [InlineData("Sample:Declared:a:Radius")]
    [InlineData("Sample:Shared:a:Radius")]
    [InlineData("Sample:Copied:a:Size")]
    [InlineData("Sample:Objects:a:Radius")]
    public void Find_WhenReadOnlyOrCopiedDictionaryTakesTheKey_ReturnsNone(string key)
    {
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var options = new ReadOnlyEntryOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Immutable:a:Size")]
    [InlineData("Sample:Copied:A:Size")]
    public void Find_WhenReadOnlyOrCopiedDictionaryHoldsAnObject_ReturnsAKeyForItsPropertyWithNoSetter(
        string key
    )
    {
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var options = new ReadOnlyEntryOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(key, "Size has no setter");
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData(
        "Sample:Shapes:b:Radius",
        "Sample:Shapes:b",
        "the held ReadOnlyDictionary<String, CircleShape> can't be added to"
    )]
    [InlineData(
        "Sample:Declared:b:Radius",
        "Sample:Declared:b",
        "no property of ReadOnlyDictionary<String, CircleShape> takes this key"
    )]
    [InlineData("Sample:Shared:b:Radius", "Sample:Shared:b", "Shared has no setter")]
    [InlineData(
        "Sample:Frozen:a:Count",
        "Sample:Frozen:a",
        "no property of FrozenDictionary<String, CounterStruct> takes this key"
    )]
    [InlineData(
        "Sample:Objects:a",
        "Sample:Objects:a",
        "the held ReadOnlyDictionary<String, Object> can't be added to"
    )]
    [InlineData(
        "Sample:Names:a",
        "Sample:Names:a",
        "the held ReadOnlyDictionary<String, String> can't be added to"
    )]
    [InlineData(
        "Sample:Arrays:a:0",
        "Sample:Arrays:a",
        "the held ReadOnlyDictionary<String, Int32[]> can't be added to"
    )]
    [InlineData(
        "Sample:Lists:a:0",
        "Sample:Lists:a",
        "the held ReadOnlyDictionary<String, IReadOnlyList<Int32>> can't be added to"
    )]
    public void Find_WhenReadOnlyDictionaryCannotKeepTheValue_ReturnsTheKey(
        string key,
        string expectedPath,
        string reason
    )
    {
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var options = new ReadOnlyEntryOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(expectedPath, reason);
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Endpoints:a:Port")]
    [InlineData("Sample:Nested:Endpoints:a:Port")]
    [InlineData("Sample:Items:0:Endpoints:a:Port")]
    public void Find_WhenSetterOfAValueItsConstructorKeysCannotCreateThrows_PropagatesInsideATargetInvocationException(
        string key
    )
    {
        var data = new Dictionary<string, string?> { [key] = "0" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        var exception = Assert.Throws<TargetInvocationException>(() =>
            ConfigurationMismatchFinder.Find(section, options)
        );

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Theory]
    [InlineData("Sample:Endpoints:a:Port")]
    [InlineData("Sample:Nested:Endpoints:a:Port")]
    [InlineData("Sample:Items:0:Endpoints:a:Port")]
    public void Find_WhenValueItsConstructorKeysCannotCreateTakesTheKey_ReturnsNone(string key)
    {
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Endpoints:a")]
    [InlineData("Sample:Nested:Endpoints:a")]
    [InlineData("Sample:Items:0:Endpoints:a")]
    public void Find_WhenHeldValueCannotBeCopied_ReturnsItsKey(string prefix)
    {
        var key = $"{prefix}:Shared:Radius";
        var data = new Dictionary<string, string?> { [key] = "2" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            prefix,
            "the held EndpointRecord can't be copied to check its keys"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Fact]
    public void Find_WhenValueItsConstructorKeysCannotCreateHoldsAnObject_LeavesTheObjectUnchanged()
    {
        var data = new Dictionary<string, string?> { ["Sample:Endpoints:a:Shape:Radius"] = "2" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        // Only the options are asserted here; the tests above assert the mismatches.
        _ = ConfigurationMismatchFinder.Find(section, options);

        var radius = options.Endpoints["a"].Shape.Radius;
        Assert.Equal(0, radius);
    }

    [Theory]
    [InlineData("Sample:Links:a:Guard:Port")]
    [InlineData("Sample:Nested:Links:a:Guard:Port")]
    [InlineData("Sample:Items:0:Links:a:Guard:Port")]
    public void Find_WhenSetterUnderAParameterOfAValueItsConstructorKeysCannotCreateThrows_PropagatesInsideATargetInvocationException(
        string key
    )
    {
        var data = new Dictionary<string, string?> { [key] = "0" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        var exception = Assert.Throws<TargetInvocationException>(() =>
            ConfigurationMismatchFinder.Find(section, options)
        );

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Theory]
    [InlineData("Sample:Links:a:Guard:Port")]
    [InlineData("Sample:Nested:Links:a:Guard:Port")]
    [InlineData("Sample:Items:0:Links:a:Guard:Port")]
    public void Find_WhenObjectOfAParameterOfAValueItsConstructorKeysCannotCreateTakesTheKey_ReturnsNone(
        string key
    )
    {
        var data = new Dictionary<string, string?> { [key] = "5" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenKeyBindsUnderAParameterOfAValueItsConstructorKeysCannotCreate_LeavesTheObjectUnchanged()
    {
        var data = new Dictionary<string, string?> { ["Sample:Links:a:Guard:Port"] = "5" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        // Only the options are asserted here; the tests above assert the mismatches.
        _ = ConfigurationMismatchFinder.Find(section, options);

        var port = options.Links["a"].Guard.Port;
        Assert.Equal(1, port);
    }

    [Theory]
    [InlineData("Sample:Value:Radius")]
    [InlineData("Sample:Price:Amount")]
    [InlineData("Sample:Nested:Value:Radius")]
    [InlineData("Sample:Items:0:Value:Radius")]
    public void Find_WhenPropertyWithNoSetterOfATypeConvertedFromAStringHoldsAnObject_ReturnsNone(
        string key
    )
    {
        var data = new Dictionary<string, string?> { [key] = "2" };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("Sample:Value:Bad")]
    [InlineData("Sample:Nested:Value:Bad")]
    [InlineData("Sample:Items:0:Value:Bad")]
    public void Find_WhenObjectAPropertyWithNoSetterHoldsTakesNoSuchKey_ReturnsTheKey(string key)
    {
        var data = new Dictionary<string, string?> { [key] = "2" };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(key, "no property of CircleShape takes this key");
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Empty:Radius", "Sample:Empty")]
    [InlineData("Sample:Nested:Empty:Radius", "Sample:Nested:Empty")]
    [InlineData("Sample:Items:0:Empty:Radius", "Sample:Items:0:Empty")]
    public void Find_WhenPropertyWithNoSetterOfATypeConvertedFromAStringHoldsNoObject_ReturnsTheProperty(
        string key,
        string expectedPath
    )
    {
        var data = new Dictionary<string, string?> { [key] = "2" };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(expectedPath, "Empty has no setter");
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Theory]
    [InlineData("Sample:Held:Amount")]
    [InlineData("Sample:Missing:Size")]
    [InlineData("Sample:Records:0:Size")]
    public void Find_WhenChildKeysBindToATypeConvertedFromAString_ReturnsNone(string key)
    {
        var data = new Dictionary<string, string?> { [key] = "2" };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenTypeConvertedFromAStringCannotBeCreatedForItsChildKeys_ReturnsTheProperty()
    {
        var data = new Dictionary<string, string?> { ["Sample:Missing:Amount"] = "2" };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            "Sample:Missing",
            "ConvertibleRecord can't be created from configuration"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Fact]
    public void Find_WhenSetterOfAHeldValueOfAConvertedTypeThrows_PropagatesInsideATargetInvocationException()
    {
        var data = new Dictionary<string, string?> { ["Sample:Map:a:Amount"] = "-1" };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        var exception = Assert.Throws<TargetInvocationException>(() =>
            ConfigurationMismatchFinder.Find(section, options)
        );

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Theory]
    [InlineData("Sample:Count", "Int32")]
    [InlineData("Sample:Limit", "Int32?")]
    [InlineData("Sample:Name", "String")]
    public void Find_WhenKeyOfATypeBoundFromAValueHasChildKeys_ReturnsTheKey(
        string key,
        string typeName
    )
    {
        var childKey = $"{key}:Bad";
        var data = new Dictionary<string, string?> { [key] = "1", [childKey] = "2" };
        var section = CreateSection(data);
        var options = new SampleOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            key,
            $"{typeName} is bound from a value, not child keys"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Fact]
    public void Find_WhenKeyOfATypeBoundFromChildKeysHasAValue_ReturnsTheValue()
    {
        var data = new Dictionary<string, string?>
        {
            ["Sample:Nested"] = "a",
            ["Sample:Nested:Count"] = "4",
        };
        var section = CreateSection(data);
        var options = new SampleOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            "Sample:Nested",
            "NestedOptions is bound from child keys, not a value"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Fact]
    public void Find_WhenKeyOfATypeBoundFromChildKeysHasAValue_ReturnsTheMismatchOfItsChildKey()
    {
        var data = new Dictionary<string, string?>
        {
            ["Sample:Nested"] = "a",
            ["Sample:Nested:Bad"] = "1",
        };
        var section = CreateSection(data);
        var options = new SampleOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            "Sample:Nested:Bad",
            "no property of NestedOptions takes this key"
        );
        Assert.Contains(expected, mismatches);
    }

    [Fact]
    public void Find_WhenKeyOfATypeBoundFromAValueHasChildKeysAndAValueThatCannotBeConverted_ReturnsBothMismatches()
    {
        var data = new Dictionary<string, string?>
        {
            ["Sample:Count"] = "many",
            ["Sample:Count:Bad"] = "2",
        };
        var section = CreateSection(data);
        var options = new SampleOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        ConfigurationMismatch[] expected =
        [
            new("Sample:Count", "Int32 is bound from a value, not child keys"),
            new("Sample:Count", "the value can't be converted to Int32"),
        ];
        var ordered = mismatches
            .OrderBy(mismatch => mismatch.Path, StringComparer.Ordinal)
            .ThenBy(mismatch => mismatch.Reason, StringComparer.Ordinal);
        Assert.Equal(expected, ordered);
    }

    [Fact]
    public void Find_WhenDictionaryValueHasAValueAndChildKeys_ReturnsTheKey()
    {
        var data = new Dictionary<string, string?>
        {
            ["Sample:Boxes:a"] = "x",
            ["Sample:Boxes:a:Port"] = "0",
        };
        var section = CreateSection(data);
        var options = new HeldObjectOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        var expected = new ConfigurationMismatch(
            "Sample:Boxes:a",
            "Object is bound from a value, not child keys"
        );
        var mismatch = Assert.Single(mismatches);
        Assert.Equal(expected, mismatch);
    }

    [Fact]
    public void Find_WhenHeldValueThatCannotBeCopiedHoldsNoChildKeys_ReturnsNone()
    {
        var data = new Dictionary<string, string?> { ["Sample:Shapes:a"] = "" };
        var section = CreateSection(data);
        var options = new HiddenEntryOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenKeyBindsUnderAnArrayAParameterOfAValueTakes_ReturnsNone()
    {
        var data = new Dictionary<string, string?> { ["Sample:Hosted:a:Hosts:0"] = "k" };
        var section = CreateSection(data);
        var options = new EndpointOptions();

        var mismatches = ConfigurationMismatchFinder.Find(section, options);

        Assert.Empty(mismatches);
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

        public int Count { get; set; }

        public int? Limit { get; set; }

        public byte[] Data { get; set; } = [];

        public NestedOptions Nested { get; set; } = new();

        public List<NestedOptions> Items { get; set; } = [];
    }

    private sealed class ReadOnlyOptions
    {
        public int Fixed { get; } = 1;

        public string[] Codes { get; } = [];

        public NestedOptions Nested { get; } = new();

        public List<NestedOptions> Items { get; } = [];
    }

    private sealed class CollectionOptions
    {
        public ImmutableArray<string> Tags { get; set; } = [];

        public ImmutableList<string> Names { get; } = [];

        public Dictionary<int, string> Ports { get; set; } = [];

        public Dictionary<DayOfWeek, NestedOptions> Days { get; set; } = [];
    }

    /// <summary>
    /// A list whose <c>ICollection&lt;int&gt;.IsReadOnly</c> throws, as a collection of the caller's can.
    /// </summary>
    private sealed class ThrowingCollection : List<int>, ICollection<int>
    {
        /// <summary>
        /// Gets whether the collection is read-only, which always throws.
        /// </summary>
        bool ICollection<int>.IsReadOnly =>
            throw new NotSupportedException("The collection fails.");
    }

    /// <summary>
    /// Options whose list property holds a <see cref="ThrowingCollection" />, which the configuration binder adds to.
    /// </summary>
    private sealed class ThrowingHeldCollectionOptions
    {
        /// <summary>
        /// Gets or sets the items, a list whose read-only state can't be read.
        /// </summary>
        public IList<int> Items { get; set; } = new ThrowingCollection { 1 };
    }

    private sealed class NestedOptions
    {
        public int Count { get; set; }
    }

    /// <summary>
    /// Options that hold <see cref="HeldCollectionOptions" /> at depth: in a property that holds a value, and as the
    /// elements of a list, which the configuration binder creates with their initializers.
    /// </summary>
    private sealed class HeldCollectionHolder
    {
        /// <summary>
        /// Gets or sets the nested options, which hold a value from the initializer.
        /// </summary>
        public HeldCollectionOptions Nested { get; set; } = new();

        /// <summary>
        /// Gets or sets the options in a list, each created by the binder.
        /// </summary>
        public List<HeldCollectionOptions> Items { get; set; } = [];
    }

    /// <summary>
    /// Options that hold <see cref="HeldEntryOptions" /> at depth: in a property that holds a value, and as the
    /// elements of a list, which the configuration binder creates with their initializers.
    /// </summary>
    private sealed class HeldEntryHolder
    {
        /// <summary>
        /// Gets or sets the held options, which hold a value from the initializer.
        /// </summary>
        public HeldEntryOptions Held { get; set; } = new();

        /// <summary>
        /// Gets or sets the options in a list, each created by the binder.
        /// </summary>
        public List<HeldEntryOptions> Items { get; set; } = [];
    }

    /// <summary>
    /// Options whose dictionary property holds a <see cref="ThrowingLookup" />, which the configuration binder reads
    /// with <c>TryGetValue</c>.
    /// </summary>
    private sealed class ThrowingLookupOptions
    {
        /// <summary>
        /// Gets or sets the shapes, a dictionary whose lookup throws.
        /// </summary>
        public Dictionary<string, CircleShape> Shapes { get; set; } = new ThrowingLookup();
    }

    private sealed class UnboundOptions
    {
        public ISet<int>? Codes { get; set; }

        public IReadOnlySet<int>? Flags { get; set; }

        public Dictionary<Guid, int> ByGuid { get; set; } = [];
    }

    private sealed class ShapeOptions
    {
        public List<IShape> Shapes { get; set; } = [];
    }

    private sealed class CountOptions
    {
        public List<int> Counts { get; set; } = [];
    }

    private sealed class PropertyOptions
    {
        public IShape? Shape { get; set; }

        public ShapeBase? Base { get; set; }

        public HiddenShape? Hidden { get; set; }

        public PointRecord? Point { get; set; }

        public IShape Held { get; set; } = new CircleShape();

        public ShapeHolder Nested { get; set; } = new();

        public ShapeHolder? Missing { get; set; }

        public ShapeHolder? Absent { get; }

        public ShapeHolder Fixed { get; } = new() { Shape = new CircleShape() };

        public List<ShapeHolder> Items { get; set; } = [];

        public ShapeWrapper? Wrapper { get; set; }

        public ShapeStruct Plain { get; set; }

        public ShapeStruct? Optional { get; set; }

        public ShapeBase BaseHeld { get; set; } = new DerivedShape();

        public IShape FixedShape { get; } = new CircleShape();

        public object? ObjectHeld { get; set; } = new CircleShape();

        public ShapeParameter? Param { get; set; }
    }

    private sealed class HiddenShape
    {
        private HiddenShape() { }

        public int Radius { get; set; }

        /// <summary>
        /// Creates a shape, which only this class can do, since its constructor is private.
        /// </summary>
        /// <returns>The shape.</returns>
        public static HiddenShape Create() => new();
    }

    /// <summary>
    /// Options whose dictionary holds a <see cref="HiddenShape" />, which has no public constructor to copy it with.
    /// </summary>
    private sealed class HiddenEntryOptions
    {
        /// <summary>
        /// Gets or sets the shapes, a dictionary that holds a shape under the key a.
        /// </summary>
        public Dictionary<string, HiddenShape> Shapes { get; set; } =
            new() { ["a"] = HiddenShape.Create() };
    }

    private sealed class DerivedShape : ShapeBase
    {
        public string? Extra { get; set; }
    }

    private sealed record ShapeParameter(IShape Shape);

    private sealed record ShapeWrapper(int Size)
    {
        public IShape? Shape { get; set; }
    }
}
