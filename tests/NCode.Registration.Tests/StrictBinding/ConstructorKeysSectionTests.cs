// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class ConstructorKeysSectionTests
{
    #region Key Property Tests

    [Fact]
    public void Key_WhenRead_ReturnsTheKeyOfTheSection()
    {
        var section = CreateConstructorKeys();

        var key = section.Key;

        Assert.Equal("Sample", key);
    }

    #endregion

    #region Path Property Tests

    [Fact]
    public void Path_WhenRead_ReturnsThePathOfTheSection()
    {
        var section = CreateConstructorKeys();

        var path = section.Path;

        Assert.Equal("Root:Sample", path);
    }

    #endregion

    #region Value Property Tests

    [Fact]
    public void Value_WhenRead_ReturnsNull()
    {
        var section = CreateConstructorKeys();

        var value = section.Value;

        Assert.Null(value);
    }

    [Fact]
    public void Value_WhenWritten_ThrowsNotSupportedException()
    {
        var section = CreateConstructorKeys();

        var exception = Assert.Throws<NotSupportedException>(() => section.Value = "5");

        Assert.Equal("A section of constructor keys is read-only.", exception.Message);
    }

    #endregion

    #region Item Property Tests

    [Fact]
    public void Item_WhenKeyIsAConstructorKey_ReturnsItsValue()
    {
        var section = CreateConstructorKeys();

        var value = section["x"];

        Assert.Equal("1", value);
    }

    [Fact]
    public void Item_WhenKeyIsNotAConstructorKey_ReturnsNull()
    {
        var section = CreateConstructorKeys();

        var value = section["Y"];

        Assert.Null(value);
    }

    [Fact]
    public void Item_WhenWritten_ThrowsNotSupportedException()
    {
        var section = CreateConstructorKeys();

        var exception = Assert.Throws<NotSupportedException>(() => section["X"] = "5");

        Assert.Equal("A section of constructor keys is read-only.", exception.Message);
    }

    #endregion

    #region GetChildren Tests

    [Fact]
    public void GetChildren_WhenCalled_ReturnsTheConstructorKeysAlone()
    {
        var section = CreateConstructorKeys();

        var children = section.GetChildren();

        var child = Assert.Single(children);
        Assert.Equal("Root:Sample:X", child.Path);
    }

    #endregion

    #region GetReloadToken Tests

    [Fact]
    public void GetReloadToken_WhenCalled_ReturnsATokenThatHasNotChanged()
    {
        var section = CreateConstructorKeys();

        var token = section.GetReloadToken();

        Assert.False(token.HasChanged);
    }

    #endregion

    #region GetSection Tests

    [Fact]
    public void GetSection_WhenKeyIsAConstructorKey_ReturnsItsSection()
    {
        var section = CreateConstructorKeys();

        var child = section.GetSection("x");

        Assert.Equal("Root:Sample:X", child.Path);
        Assert.Equal("1", child.Value);
    }

    [Fact]
    public void GetSection_WhenKeyIsNotAConstructorKey_ReturnsASectionBelowItWithNoValue()
    {
        var section = CreateConstructorKeys();

        var child = section.GetSection("Y");

        Assert.Equal("Y", child.Key);
        Assert.Equal("Root:Sample:Y", child.Path);
        Assert.Null(child.Value);
    }

    #endregion

    private static ConstructorKeysSection CreateConstructorKeys()
    {
        var data = new Dictionary<string, string?>
        {
            ["Root:Sample:X"] = "1",
            ["Root:Sample:Y"] = "2",
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        var section = configuration.GetSection("Root:Sample");
        var key = section.GetSection("X");
        return new ConstructorKeysSection(section, [key]);
    }
}
