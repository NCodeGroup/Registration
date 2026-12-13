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
}
