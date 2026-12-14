// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using Microsoft.Extensions.Configuration;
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

    [Fact]
    public void Existing_WhenCalled_ReturnsATargetThatCannotBeAssigned()
    {
        var instance = new HolderOptions();

        var target = BindingTarget.Existing(instance);

        Assert.False(target.CanAssign);
    }

    #endregion

    #region Created Tests

    [Fact]
    public void Created_WhenTypeHasAParameterlessConstructor_ReturnsATargetThatCreatesIt()
    {
        var section = CreateSection([]);

        var target = BindingTarget.Created(typeof(GuardedOptions), section);

        Assert.False(target.HasInstance);
        Assert.False(target.HoldsValue);
        Assert.IsType<GuardedOptions>(target.Instance);
    }

    [Fact]
    public void Created_WhenSectionHoldsConstructorKeys_ReturnsATargetThatCreatesItFromThem()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Count"] = "2" });

        var target = BindingTarget.Created(typeof(RecordWrapper), section);

        var wrapper = Assert.IsType<RecordWrapper>(target.Instance);
        Assert.Equal(2, wrapper.Count);
    }

    #endregion

    #region Entry Tests

    [Fact]
    public void Entry_WhenCalled_ReturnsATargetThatHoldsTheValue()
    {
        var value = new GuardedOptions();

        var target = BindingTarget.Entry(value);

        Assert.True(target.HasInstance);
        Assert.True(target.HoldsValue);
        Assert.Same(value, target.Instance);
    }

    [Fact]
    public void Entry_WhenCalled_ReturnsATargetThatCanBeAssigned()
    {
        var value = new GuardedOptions();

        var target = BindingTarget.Entry(value);

        Assert.True(target.CanAssign);
    }

    [Fact]
    public void Entry_WhenCalled_ReturnsATargetThatNamesNoProperty()
    {
        var value = new GuardedOptions();

        var target = BindingTarget.Entry(value);

        Assert.Null(target.MemberName);
    }

    #endregion

    #region ForMember Tests

    [Fact]
    public void ForMember_WhenMemberIsAConstructorParameter_ReturnsATargetThatCreatesIt()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = new ConfigurationMember("guarded", typeof(GuardedOptions), true, null);
        var section = CreateSection([]);

        var memberTarget = target.ForMember(member, section);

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
        var section = CreateSection([]);

        var memberTarget = target.ForMember(member, section);

        Assert.True(memberTarget.HoldsValue);
        Assert.Same(instance.Held, memberTarget.Instance);
    }

    [Fact]
    public void ForMember_WhenPropertyWithASetterHoldsAValue_ReturnsATargetWithAnInstance()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Held));
        var section = CreateSection([]);

        var memberTarget = target.ForMember(member, section);

        Assert.True(memberTarget.HasInstance);
    }

    [Fact]
    public void ForMember_WhenPropertyWithASetterHoldsNoValue_ReturnsATargetThatCreatesIt()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Missing));
        var section = CreateSection([]);

        var memberTarget = target.ForMember(member, section);

        Assert.False(memberTarget.HasInstance);
        Assert.False(memberTarget.HoldsValue);
        Assert.IsType<GuardedOptions>(memberTarget.Instance);
    }

    [Fact]
    public void ForMember_WhenPropertyWithNoSetterHoldsNoValue_ReturnsATargetWithNoInstance()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Absent));
        var section = CreateSection([]);

        var memberTarget = target.ForMember(member, section);

        Assert.True(memberTarget.HasInstance);
        Assert.False(memberTarget.HoldsValue);
        Assert.Null(memberTarget.Instance);
    }

    [Fact]
    public void ForMember_WhenPropertyHasNoSetter_ReturnsATargetThatCannotBeAssigned()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Absent));
        var section = CreateSection([]);

        var memberTarget = target.ForMember(member, section);

        Assert.False(memberTarget.CanAssign);
    }

    [Fact]
    public void ForMember_WhenMemberIsAProperty_ReturnsATargetThatNamesIt()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Held));
        var section = CreateSection([]);

        var memberTarget = target.ForMember(member, section);

        Assert.Equal(nameof(HolderOptions.Held), memberTarget.MemberName);
    }

    [Fact]
    public void ForMember_WhenMemberIsAConstructorParameter_ReturnsATargetThatNamesNoProperty()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = new ConfigurationMember("guarded", typeof(GuardedOptions), true, null);
        var section = CreateSection([]);

        var memberTarget = target.ForMember(member, section);

        Assert.Null(memberTarget.MemberName);
    }

    [Fact]
    public void ForMember_WhenObjectIsCreatedFromConstructorKeys_ReturnsATargetThatHoldsItsPropertyValue()
    {
        var section = CreateSection(new Dictionary<string, string?> { ["Sample:Count"] = "2" });
        var target = BindingTarget.Created(typeof(RecordWrapper), section);
        var member = GetMember(typeof(RecordWrapper), nameof(RecordWrapper.Held));
        var heldSection = section.GetSection("Held");

        var memberTarget = target.ForMember(member, heldSection);

        Assert.True(memberTarget.HoldsValue);
        Assert.True(memberTarget.HasInstance);
    }

    [Fact]
    public void ForMember_WhenObjectCannotBeCreated_ReturnsATargetThatCannotTell()
    {
        var section = CreateSection([]);
        var target = BindingTarget.Created(typeof(IShape), section);
        var member = GetMember(typeof(IShape), nameof(IShape.Radius));

        var memberTarget = target.ForMember(member, section);

        Assert.Null(memberTarget.HoldsValue);
        Assert.Null(memberTarget.Instance);
    }

    [Fact]
    public void ForMember_WhenGetterThrows_ThrowsTheGetterExceptionOnlyWhenTheValueIsRead()
    {
        var target = BindingTarget.Existing(new HolderOptions());
        var member = GetMember(typeof(HolderOptions), nameof(HolderOptions.Broken));
        var section = CreateSection([]);
        var memberTarget = target.ForMember(member, section);

        var exception = Assert.Throws<TargetInvocationException>(() => memberTarget.HoldsValue);

        Assert.IsType<NotSupportedException>(exception.InnerException);
    }

    #endregion

    private static ConfigurationMember GetMember(Type type, string key)
    {
        var members = ConfigurationMemberMap.Create(type, hasInstance: true);
        return members[key];
    }

    private static IConfigurationSection CreateSection(Dictionary<string, string?> data)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        return configuration.GetSection("Sample");
    }

    private sealed class HolderOptions
    {
        public GuardedOptions Held { get; set; } = new();

        public GuardedOptions? Missing { get; set; }

        public GuardedOptions? Absent { get; }

        public GuardedOptions Broken => throw new NotSupportedException("The getter fails.");
    }
}
