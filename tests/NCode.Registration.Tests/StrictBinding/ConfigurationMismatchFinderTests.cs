// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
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

    private sealed class NestedOptions
    {
        public int Count { get; set; }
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
