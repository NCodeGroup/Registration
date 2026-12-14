// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using Microsoft.Extensions.Configuration;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class ConfigurationElementProbeTests
{
    #region IsLeftOut Tests

    [Fact]
    public void IsLeftOut_WhenElementBinds_ReturnsFalse()
    {
        var element = CreateElement("Sample:Items:0:Port", "2");

        var isLeftOut = ConfigurationElementProbe.IsLeftOut(element, typeof(GuardedItem));

        Assert.False(isLeftOut);
    }

    [Theory]
    [InlineData("Sample:Items:0:Radius", "2")]
    [InlineData("Sample:Items:0", "")]
    public void IsLeftOut_WhenElementIsAnInterface_ReturnsTrue(string key, string value)
    {
        var element = CreateElement(key, value);

        var isLeftOut = ConfigurationElementProbe.IsLeftOut(element, typeof(IShape));

        Assert.True(isLeftOut);
    }

    [Fact]
    public void IsLeftOut_WhenElementIsAnEmptyArray_ReturnsFalse()
    {
        var element = CreateElement("Sample:Items:0", "");

        var isLeftOut = ConfigurationElementProbe.IsLeftOut(element, typeof(string[]));

        Assert.False(isLeftOut);
    }

    [Fact]
    public void IsLeftOut_WhenElementMissesAConstructorParameter_ReturnsTrue()
    {
        var element = CreateElement("Sample:Items:0:X", "1");

        var isLeftOut = ConfigurationElementProbe.IsLeftOut(element, typeof(PointRecord));

        Assert.True(isLeftOut);
    }

    [Fact]
    public void IsLeftOut_WhenElementSetterThrows_ThrowsTargetInvocationExceptionAroundIt()
    {
        var element = CreateElement("Sample:Items:0:Port", "0");

        var exception = Assert.Throws<TargetInvocationException>(() =>
            ConfigurationElementProbe.IsLeftOut(element, typeof(GuardedItem))
        );

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Theory]
    [InlineData("Sample:Items:0:Port", "2")]
    [InlineData("Sample:Items:0", "")]
    public void IsLeftOut_WhenElementConstructorThrows_ThrowsTheBinderExceptionAroundIt(
        string key,
        string value
    )
    {
        var element = CreateElement(key, value);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            ConfigurationElementProbe.IsLeftOut(element, typeof(ThrowingItem))
        );

        var invocation = Assert.IsType<TargetInvocationException>(exception.InnerException);
        Assert.IsType<NotSupportedException>(invocation.InnerException);
    }

    #endregion

    private static IConfigurationSection CreateElement(string key, string value)
    {
        var data = new Dictionary<string, string?> { [key] = value };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        return configuration.GetSection("Sample:Items:0");
    }

    private interface IShape
    {
        int Radius { get; set; }
    }

    private sealed class GuardedItem
    {
        public int Port
        {
            get;
            set => field = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
        } = 1;
    }

    private sealed class ThrowingItem
    {
        public ThrowingItem() => throw new NotSupportedException("The item can't be made.");

        public int Port { get; set; }
    }

    private sealed record PointRecord(int X, int Y);
}
