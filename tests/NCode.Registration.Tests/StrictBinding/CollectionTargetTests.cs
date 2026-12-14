// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class CollectionTargetTests
{
    #region FindReadOnlyType Tests

    [Fact]
    public void FindReadOnlyType_WhenHeldCollectionIsReadOnly_ReturnsItsType()
    {
        int[] held = [1];
        var target = BindingTarget.Existing(held);
        var collection = new CollectionTarget(typeof(IList<int>), typeof(int), target);

        var readOnlyType = collection.FindReadOnlyType();

        Assert.Equal(typeof(int[]), readOnlyType);
    }

    #endregion

    #region FindEntry Tests

    [Fact]
    public void FindEntry_WhenDictionaryHoldsTheKey_ReturnsTheValue()
    {
        var value = new SizeRecord(1);
        var held = new Dictionary<string, SizeRecord> { ["a"] = value };
        var collection = CreateCollection(typeof(Dictionary<string, SizeRecord>), held);

        var entry = collection.FindEntry("a");

        Assert.Same(value, entry);
    }

    [Fact]
    public void FindEntry_WhenDictionaryHoldsTheKeyInAnotherCase_ReturnsNull()
    {
        var held = new Dictionary<string, SizeRecord> { ["A"] = new SizeRecord(1) };
        var collection = CreateCollection(typeof(Dictionary<string, SizeRecord>), held);

        var entry = collection.FindEntry("a");

        Assert.Null(entry);
    }

    [Fact]
    public void FindEntry_WhenDictionaryComparerIgnoresCase_ReturnsTheValue()
    {
        var value = new SizeRecord(1);
        var held = new Dictionary<string, SizeRecord>(StringComparer.OrdinalIgnoreCase)
        {
            ["A"] = value,
        };
        var collection = CreateCollection(typeof(IDictionary<string, SizeRecord>), held);

        var entry = collection.FindEntry("a");

        Assert.Same(value, entry);
    }

    [Fact]
    public void FindEntry_WhenCopiedDictionaryComparerIgnoresCase_ReturnsNull()
    {
        var held = new Dictionary<string, SizeRecord>(StringComparer.OrdinalIgnoreCase)
        {
            ["A"] = new SizeRecord(1),
        };
        var collection = CreateCollection(typeof(IReadOnlyDictionary<string, SizeRecord>), held);

        var entry = collection.FindEntry("a");

        Assert.Null(entry);
    }

    [Fact]
    public void FindEntry_WhenTryGetValueThrows_PropagatesInsideATargetInvocationException()
    {
        var held = new ThrowingLookup();
        var collection = CreateCollection(typeof(Dictionary<string, CircleShape>), held);

        var exception = Assert.Throws<TargetInvocationException>(() => collection.FindEntry("a"));

        var inner = Assert.IsType<NotSupportedException>(exception.InnerException);
        Assert.Equal("The lookup fails.", inner.Message);
    }

    #endregion

    /// <summary>
    /// Creates the collection target of a section that binds into a dictionary type a dictionary holds.
    /// </summary>
    /// <param name="type">The dictionary type.</param>
    /// <param name="held">The dictionary it holds.</param>
    /// <returns>The collection target.</returns>
    private static CollectionTarget CreateCollection(Type type, object held)
    {
        var valueType = type.GenericTypeArguments[1];
        var target = BindingTarget.Entry(held);
        return new CollectionTarget(type, valueType, target);
    }
}
