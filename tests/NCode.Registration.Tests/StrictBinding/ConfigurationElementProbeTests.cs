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

        var isLeftOut = ConfigurationElementProbe.IsLeftOut(element, typeof(GuardedOptions));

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
            ConfigurationElementProbe.IsLeftOut(element, typeof(GuardedOptions))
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
            ConfigurationElementProbe.IsLeftOut(element, typeof(ThrowingOptions))
        );

        var invocation = Assert.IsType<TargetInvocationException>(exception.InnerException);
        Assert.IsType<NotSupportedException>(invocation.InnerException);
    }

    [Theory]
    [InlineData("Sample:Items:0:Port", "abc", typeof(GuardedOptions))]
    [InlineData("Sample:Items:0", "", typeof(int))]
    public void IsLeftOut_WhenValueCannotBeConverted_ThrowsTheBinderExceptionAroundTheConverterException(
        string key,
        string value,
        Type elementType
    )
    {
        var element = CreateElement(key, value);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            ConfigurationElementProbe.IsLeftOut(element, elementType)
        );

        Assert.IsType<ArgumentException>(exception.InnerException);
    }

    #endregion

    #region Create Tests

    [Fact]
    public void Create_WhenSectionHoldsNoConstructorKey_ReturnsTheInstanceItsConstructorCreates()
    {
        var section = CreateSection([]);

        var instance = ConfigurationElementProbe.Create(section, typeof(GuardedOptions));

        var options = Assert.IsType<GuardedOptions>(instance);
        Assert.Equal(1, options.Port);
    }

    [Theory]
    [InlineData(typeof(IShape))]
    [InlineData(typeof(PointRecord))]
    public void Create_WhenBinderCannotCreateTypeWithoutKeys_ReturnsNull(Type type)
    {
        var section = CreateSection([]);

        var instance = ConfigurationElementProbe.Create(section, type);

        Assert.Null(instance);
    }

    [Fact]
    public void Create_WhenConstructorThrows_ReturnsNull()
    {
        var section = CreateSection([]);

        var instance = ConfigurationElementProbe.Create(section, typeof(ThrowingOptions));

        Assert.Null(instance);
    }

    [Fact]
    public void Create_WhenTypeIsANullableValueType_ReturnsTheInstanceOfTheUnderlyingType()
    {
        var section = CreateSection([]);

        var instance = ConfigurationElementProbe.Create(section, typeof(ShapeStruct?));

        Assert.IsType<ShapeStruct>(instance);
    }

    [Fact]
    public void Create_WhenSectionHoldsConstructorKeys_ReturnsTheInstanceItCreatesFromThem()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:X"] = "3", ["Sample:Y"] = "4" }
        );

        var instance = ConfigurationElementProbe.Create(section, typeof(PointRecord));

        Assert.Equal(new PointRecord(3, 4), instance);
    }

    [Fact]
    public void Create_WhenSectionHoldsOtherKeys_BindsNoneOfThem()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:Port"] = "5", ["Sample:Bad"] = "6" }
        );

        var instance = ConfigurationElementProbe.Create(section, typeof(GuardedOptions));

        var options = Assert.IsType<GuardedOptions>(instance);
        Assert.Equal(1, options.Port);
    }

    [Fact]
    public void Create_WhenConstructorKeyCannotBeConverted_ReturnsNull()
    {
        var section = CreateSection(
            new Dictionary<string, string?> { ["Sample:X"] = "abc", ["Sample:Y"] = "4" }
        );

        var instance = ConfigurationElementProbe.Create(section, typeof(PointRecord));

        Assert.Null(instance);
    }

    #endregion

    private static IConfigurationSection CreateElement(string key, string value)
    {
        var data = new Dictionary<string, string?> { [key] = value };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        return configuration.GetSection("Sample:Items:0");
    }

    private static IConfigurationSection CreateSection(Dictionary<string, string?> data)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        return configuration.GetSection("Sample");
    }
}
