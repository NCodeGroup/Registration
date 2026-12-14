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

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(SampleOptions));

        Assert.Empty(mismatches);
    }

    [Fact]
    public void Find_WhenSectionIsAbsent_ReturnsNone()
    {
        var section = CreateSection([]);

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(SampleOptions));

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

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(SampleOptions));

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

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(ReadOnlyOptions));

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

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(CollectionOptions));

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

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(CollectionOptions));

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

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(UnboundOptions));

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

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(ShapeOptions));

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

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(ShapeOptions));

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

        var mismatches = ConfigurationMismatchFinder.Find(section, typeof(CountOptions));

        var mismatch = Assert.Single(mismatches);
        Assert.Equal(
            new ConfigurationMismatch("Sample:Counts:0", "the value can't be converted to Int32"),
            mismatch
        );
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
}
