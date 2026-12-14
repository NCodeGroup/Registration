// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class ConfigurationMismatchMessageTests
{
    #region Format Tests

    [Fact]
    public void Format_WhenMismatchesAreUnordered_ListsThemByPathIgnoringCase()
    {
        ConfigurationMismatch[] mismatches =
        [
            new("Sample:b", "second"),
            new("Sample:C", "third"),
            new("Sample:A", "first"),
        ];

        var message = ConfigurationMismatchMessage.Format("Sample", typeof(int?), mismatches);

        string[] expectedLines =
        [
            "The configuration section 'Sample' does not match Int32?:",
            "- 'Sample:A': first",
            "- 'Sample:b': second",
            "- 'Sample:C': third",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, message);
    }

    #endregion

    #region FormatUnknownChildren Tests

    [Fact]
    public void FormatUnknownChildren_WhenPathsAreUnordered_ListsThemByPathIgnoringCase()
    {
        string[] keyPaths = ["Identity:b", "Identity:C", "Identity:A"];

        var message = ConfigurationMismatchMessage.FormatUnknownChildren("Identity", keyPaths);

        string[] expectedLines =
        [
            "The configuration section 'Identity' has keys that no options type takes:",
            "- 'Identity:A'",
            "- 'Identity:b'",
            "- 'Identity:C'",
        ];
        var expected = string.Join(Environment.NewLine, expectedLines);
        Assert.Equal(expected, message);
    }

    #endregion

    #region TypeName Tests

    [Theory]
    [InlineData(typeof(int), "Int32")]
    [InlineData(typeof(int?), "Int32?")]
    [InlineData(typeof(byte[]), "Byte[]")]
    [InlineData(typeof(Dictionary<string, List<int>>), "Dictionary<String, List<Int32>>")]
    public void TypeName_WhenTypeIsInANamespace_NamesItWithoutTheNamespace(
        Type type,
        string expected
    )
    {
        var name = ConfigurationMismatchMessage.TypeName(type);

        Assert.Equal(expected, name);
    }

    #endregion
}
