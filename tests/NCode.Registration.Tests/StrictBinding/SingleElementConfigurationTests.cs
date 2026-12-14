// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class SingleElementConfigurationTests
{
    #region Item Property Tests

    [Fact]
    public void Item_WhenRead_ReturnsNull()
    {
        var element = CreateElement();
        var configuration = new SingleElementConfiguration(element);

        var value = configuration["Weight"];

        Assert.Null(value);
    }

    [Fact]
    public void Item_WhenWritten_ThrowsNotSupportedException()
    {
        var element = CreateElement();
        var configuration = new SingleElementConfiguration(element);

        var exception = Assert.Throws<NotSupportedException>(() => configuration["Weight"] = "5");

        Assert.Equal("The configuration of a single element is read-only.", exception.Message);
    }

    #endregion

    #region GetChildren Tests

    [Fact]
    public void GetChildren_WhenCalled_ReturnsOnlyTheElement()
    {
        var element = CreateElement();
        var configuration = new SingleElementConfiguration(element);

        var children = configuration.GetChildren();

        var child = Assert.Single(children);
        Assert.Same(element, child);
    }

    #endregion

    #region GetReloadToken Tests

    [Fact]
    public void GetReloadToken_WhenCalled_ReturnsTheElementsToken()
    {
        var element = CreateElement();
        var configuration = new SingleElementConfiguration(element);
        var expected = element.GetReloadToken();

        var token = configuration.GetReloadToken();

        Assert.Same(expected, token);
    }

    #endregion

    #region GetSection Tests

    [Fact]
    public void GetSection_WhenKeyIsTheElementsKeyInAnotherCase_ReturnsTheElement()
    {
        var element = CreateElement();
        var configuration = new SingleElementConfiguration(element);

        var section = configuration.GetSection("FIRST");

        Assert.Same(element, section);
    }

    [Fact]
    public void GetSection_WhenKeyIsAnotherKey_ThrowsNotSupportedException()
    {
        var element = CreateElement();
        var configuration = new SingleElementConfiguration(element);

        var exception = Assert.Throws<NotSupportedException>(() =>
            configuration.GetSection("Second")
        );

        Assert.Equal(
            "The configuration of a single element has no other child.",
            exception.Message
        );
    }

    #endregion

    private static IConfigurationSection CreateElement()
    {
        var data = new Dictionary<string, string?> { ["Sample:Lookup:First:Weight"] = "4" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        return configuration.GetSection("Sample:Lookup:First");
    }
}
