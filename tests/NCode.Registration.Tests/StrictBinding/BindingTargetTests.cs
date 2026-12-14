// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class BindingTargetTests
{
    #region Existing Tests

    [Fact]
    public void Existing_WhenCalled_ReturnsATargetThatHoldsTheInstance()
    {
        var instance = new HolderOptions();

        var target = BindingTarget.Existing(instance);

        Assert.True(target.HasInstance);
        Assert.True(target.HoldsValue);
        Assert.Same(instance, target.Instance);
    }

    #endregion

    #region Created Tests

    [Fact]
    public void Created_WhenTypeHasAParameterlessConstructor_ReturnsATargetThatCreatesIt()
    {
        var target = BindingTarget.Created(typeof(GuardedOptions));

        Assert.False(target.HasInstance);
        Assert.False(target.HoldsValue);
        Assert.IsType<GuardedOptions>(target.Instance);
    }

    #endregion

    #region ForMember Tests

    [Fact]
    public void ForMember_WhenMemberIsAConstructorParameter_ReturnsATargetThatCreatesIt()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = new ConfigurationMember("guarded", typeof(GuardedOptions), true, null);

        var memberTarget = target.ForMember(member);

        Assert.False(memberTarget.HasInstance);
        Assert.False(memberTarget.HoldsValue);
        Assert.IsType<GuardedOptions>(memberTarget.Instance);
    }

    [Fact]
    public void ForMember_WhenPropertyHoldsAValue_ReturnsATargetThatHoldsIt()
    {
        var instance = new HolderOptions();
        var target = BindingTarget.Existing(instance);
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Held));

        var memberTarget = target.ForMember(member);

        Assert.True(memberTarget.HoldsValue);
        Assert.Same(instance.Held, memberTarget.Instance);
    }

    [Fact]
    public void ForMember_WhenPropertyWithASetterHoldsNoValue_ReturnsATargetThatCreatesIt()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Missing));

        var memberTarget = target.ForMember(member);

        Assert.False(memberTarget.HasInstance);
        Assert.False(memberTarget.HoldsValue);
        Assert.IsType<GuardedOptions>(memberTarget.Instance);
    }

    [Fact]
    public void ForMember_WhenPropertyWithNoSetterHoldsNoValue_ReturnsATargetWithNoInstance()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Absent));

        var memberTarget = target.ForMember(member);

        Assert.True(memberTarget.HasInstance);
        Assert.False(memberTarget.HoldsValue);
        Assert.Null(memberTarget.Instance);
    }

    [Fact]
    public void ForMember_WhenObjectCannotBeCreated_ReturnsATargetThatCannotTell()
    {
        var target = BindingTarget.Created(typeof(IShape));
        var member = GetMember(typeof(IShape), nameof(IShape.Radius));

        var memberTarget = target.ForMember(member);

        Assert.Null(memberTarget.HoldsValue);
        Assert.Null(memberTarget.Instance);
    }

    [Fact]
    public void ForMember_WhenGetterThrows_ThrowsTheGetterExceptionOnlyWhenTheValueIsRead()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Broken));
        var memberTarget = target.ForMember(member);

        var exception = Assert.Throws<TargetInvocationException>(() => memberTarget.HoldsValue);

        Assert.IsType<NotSupportedException>(exception.InnerException);
    }

    #endregion

    private static ConfigurationMember GetMember(Type type, string key)
    {
        var members = ConfigurationMemberMap.Create(type, hasInstance: true);
        return members[key];
    }

    private sealed class HolderOptions
    {
        public GuardedOptions Held { get; set; } = new();

        public GuardedOptions? Missing { get; set; }

        public GuardedOptions? Absent { get; }

        public GuardedOptions Broken => throw new NotSupportedException("The getter fails.");
    }
}
