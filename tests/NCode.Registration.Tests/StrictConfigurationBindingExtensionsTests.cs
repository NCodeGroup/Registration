// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using Microsoft.Extensions.Configuration;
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
        Assert.IsType<InvalidOperationException>(exception.InnerException);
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
        Assert.Equal(string.Join(Environment.NewLine, expectedLines), exception.Message);
        Assert.IsType<InvalidOperationException>(exception.InnerException);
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

    #endregion

    private static IConfigurationSection CreateSection(Dictionary<string, string?> data)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        return configuration.GetSection("Sample");
    }

    private sealed class SampleOptions
    {
        public string Name { get; set; } = "default";

        public NestedOptions Nested { get; set; } = new();

        public List<ItemOptions> Items { get; set; } = [];

        public Dictionary<string, ItemOptions> Lookup { get; set; } = [];

        public ItemOptions[] Slots { get; set; } = [];
    }

    private sealed class NestedOptions
    {
        public int Count { get; set; }
    }

    private sealed class ItemOptions
    {
        public int Weight { get; set; }
    }

    private sealed class GuardedOptions
    {
        public int Port
        {
            get;
            set => field = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
        } = 1;
    }
}
