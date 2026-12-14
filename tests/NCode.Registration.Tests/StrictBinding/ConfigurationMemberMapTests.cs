// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class ConfigurationMemberMapTests
{
    #region Create Tests

    [Fact]
    public void Create_WhenTypeHasPublicProperties_KeysThemIgnoringCase()
    {
        var name = typeof(SampleOptions).GetProperty(nameof(SampleOptions.Name));
        var fixedProperty = typeof(SampleOptions).GetProperty(nameof(SampleOptions.Fixed));
        var hidden = typeof(SampleOptions).GetProperty(nameof(SampleOptions.Hidden));

        var members = ConfigurationMemberMap.Create(typeof(SampleOptions), hasInstance: true);

        Assert.Equal(new ConfigurationMember("Name", typeof(string), true, name), members["NAME"]);
        Assert.Equal(
            new ConfigurationMember("Fixed", typeof(int), false, fixedProperty),
            members["fixed"]
        );
        Assert.Equal(
            new ConfigurationMember("Hidden", typeof(int), false, hidden),
            members["Hidden"]
        );
    }

    [Fact]
    public void Create_WhenPropertyHasConfigurationKeyName_KeysItByThatName()
    {
        var members = ConfigurationMemberMap.Create(typeof(SampleOptions), hasInstance: true);

        Assert.Equal("DisplayName", members["display_name"].Name);
        Assert.False(members.ContainsKey("DisplayName"));
    }

    [Fact]
    public void Create_WhenPropertyHasNoPublicGetterOrIsIndexer_LeavesItOut()
    {
        var members = ConfigurationMemberMap.Create(typeof(SampleOptions), hasInstance: true);

        var keys = members.Keys.Order(StringComparer.Ordinal);
        Assert.Equal(["Fixed", "Hidden", "Name", "display_name"], keys);
    }

    [Fact]
    public void Create_WhenTypeIsBoundThroughConstructor_KeysItsParameters()
    {
        var members = ConfigurationMemberMap.Create(typeof(PointRecord), hasInstance: false);

        Assert.Equal(new ConfigurationMember("X", typeof(int), true, null), members["x"]);
        Assert.Equal(new ConfigurationMember("Y", typeof(int), true, null), members["y"]);
        Assert.Equal(2, members.Count);
    }

    [Fact]
    public void Create_WhenTypeHasParameterlessConstructor_KeysItsProperties()
    {
        var text = typeof(LabelRecord).GetProperty(nameof(LabelRecord.Text));

        var members = ConfigurationMemberMap.Create(typeof(LabelRecord), hasInstance: false);

        Assert.Equal(new ConfigurationMember("Text", typeof(string), true, text), members["Text"]);
    }

    [Fact]
    public void Create_WhenConfigurationKeyNameIsBlank_KeysPropertyByItsName()
    {
        var members = ConfigurationMemberMap.Create(typeof(BlankKeyNameOptions), hasInstance: true);

        var key = Assert.Single(members.Keys);
        Assert.Equal("Title", key);
    }

    #endregion

    private sealed class SampleOptions
    {
        public string Name { get; set; } = "default";

        public int Fixed { get; } = 1;

        public int Hidden { get; private set; } = 2;

        [ConfigurationKeyName("display_name")]
        public string DisplayName { get; set; } = "";

        internal string Internal { get; set; } = "";

        public string this[int index] => Name;
    }

    private sealed class BlankKeyNameOptions
    {
        [ConfigurationKeyName(" ")]
        public string Title { get; set; } = "";
    }

    private sealed record LabelRecord
    {
        public string Text { get; init; } = "";
    }
}
