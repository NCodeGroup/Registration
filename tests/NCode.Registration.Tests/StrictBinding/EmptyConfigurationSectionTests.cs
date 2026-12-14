// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class EmptyConfigurationSectionTests
{
    #region Value Property Tests

    [Fact]
    public void Value_WhenRead_ReturnsTheValueGiven()
    {
        var section = new EmptyConfigurationSection("0", "0", "");

        var value = section.Value;

        Assert.Equal("", value);
    }

    [Fact]
    public void Value_WhenWritten_ThrowsNotSupportedException()
    {
        var section = new EmptyConfigurationSection("0", "0", "");

        var exception = Assert.Throws<NotSupportedException>(() => section.Value = "5");

        Assert.Equal("An empty configuration section is read-only.", exception.Message);
    }

    #endregion

    #region Item Property Tests

    [Fact]
    public void Item_WhenRead_ReturnsNull()
    {
        var section = new EmptyConfigurationSection("0", "0", "");

        var value = section["Port"];

        Assert.Null(value);
    }

    [Fact]
    public void Item_WhenWritten_ThrowsNotSupportedException()
    {
        var section = new EmptyConfigurationSection("0", "0", "");

        var exception = Assert.Throws<NotSupportedException>(() => section["Port"] = "5");

        Assert.Equal("An empty configuration section is read-only.", exception.Message);
    }

    #endregion

    #region GetChildren Tests

    [Fact]
    public void GetChildren_WhenCalled_ReturnsNone()
    {
        var section = new EmptyConfigurationSection("0", "0", "");

        var children = section.GetChildren();

        Assert.Empty(children);
    }

    #endregion

    #region GetReloadToken Tests

    [Fact]
    public void GetReloadToken_WhenCalled_ReturnsATokenThatHasNotChanged()
    {
        var section = new EmptyConfigurationSection("0", "0", "");

        var token = section.GetReloadToken();

        Assert.False(token.HasChanged);
    }

    #endregion

    #region GetSection Tests

    [Fact]
    public void GetSection_WhenCalled_ReturnsASectionBelowItWithNoValue()
    {
        var section = new EmptyConfigurationSection("0", "Items:0", "");

        var child = section.GetSection("Port");

        Assert.Equal("Port", child.Key);
        Assert.Equal("Items:0:Port", child.Path);
        Assert.Null(child.Value);
    }

    #endregion
}
