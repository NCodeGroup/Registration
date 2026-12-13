// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using NCode.Registration.StrictBinding;
using Xunit;

namespace NCode.Registration.Tests.StrictBinding;

public sealed class BoundTypeRulesTests
{
    #region TryGetElementType Tests

    [Theory]
    [InlineData(typeof(int[]), typeof(int))]
    [InlineData(typeof(List<string>), typeof(string))]
    [InlineData(typeof(IList<string>), typeof(string))]
    [InlineData(typeof(IEnumerable<string>), typeof(string))]
    [InlineData(typeof(IReadOnlyList<string>), typeof(string))]
    [InlineData(typeof(IReadOnlyCollection<string>), typeof(string))]
    [InlineData(typeof(HashSet<string>), typeof(string))]
    [InlineData(typeof(IReadOnlySet<string>), typeof(string))]
    [InlineData(typeof(Dictionary<string, int>), typeof(int))]
    [InlineData(typeof(IDictionary<string, int>), typeof(int))]
    [InlineData(typeof(IReadOnlyDictionary<string, int>), typeof(int))]
    public void TryGetElementType_WhenTypeIsBoundAsCollection_ReturnsElementType(
        Type type,
        Type expected
    )
    {
        var found = BoundTypeRules.TryGetElementType(type, out var elementType);

        Assert.True(found);
        Assert.Equal(expected, elementType);
    }

    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(object))]
    [InlineData(typeof(BoundTypeRulesTests))]
    public void TryGetElementType_WhenTypeIsNotBoundAsCollection_ReturnsFalse(Type type)
    {
        var found = BoundTypeRules.TryGetElementType(type, out var elementType);

        Assert.False(found);
        Assert.Null(elementType);
    }

    #endregion

    #region CanAddInPlace Tests

    [Theory]
    [InlineData(typeof(List<string>), true)]
    [InlineData(typeof(IList<string>), true)]
    [InlineData(typeof(Dictionary<string, int>), true)]
    [InlineData(typeof(BoundTypeRulesTests), true)]
    [InlineData(typeof(string[]), false)]
    [InlineData(typeof(IEnumerable<string>), false)]
    [InlineData(typeof(IReadOnlyList<string>), false)]
    [InlineData(typeof(IReadOnlyCollection<string>), false)]
    [InlineData(typeof(IReadOnlySet<string>), false)]
    [InlineData(typeof(IReadOnlyDictionary<string, int>), false)]
    public void CanAddInPlace_ReturnsWhetherTheBinderFillsAnExistingInstance(
        Type type,
        bool expected
    )
    {
        var canAdd = BoundTypeRules.CanAddInPlace(type);

        Assert.Equal(expected, canAdd);
    }

    #endregion

    #region IsBoundFromValue Tests

    [Theory]
    [InlineData(typeof(string), true)]
    [InlineData(typeof(int), true)]
    [InlineData(typeof(int?), true)]
    [InlineData(typeof(object), true)]
    [InlineData(typeof(byte[]), true)]
    [InlineData(typeof(Uri), true)]
    [InlineData(typeof(DayOfWeek), true)]
    [InlineData(typeof(string[]), false)]
    [InlineData(typeof(List<int>), false)]
    [InlineData(typeof(BoundTypeRulesTests), false)]
    public void IsBoundFromValue_ReturnsWhetherTheBinderConvertsAValue(Type type, bool expected)
    {
        var isBoundFromValue = BoundTypeRules.IsBoundFromValue(type);

        Assert.Equal(expected, isBoundFromValue);
    }

    #endregion

    #region CanConvert Tests

    [Theory]
    [InlineData(typeof(int), "42", true)]
    [InlineData(typeof(int), "many", false)]
    [InlineData(typeof(int), "", false)]
    [InlineData(typeof(int?), "", true)]
    [InlineData(typeof(int?), "many", false)]
    [InlineData(typeof(DayOfWeek), "monday", true)]
    [InlineData(typeof(DayOfWeek), "someday", false)]
    [InlineData(typeof(object), "anything", true)]
    [InlineData(typeof(byte[]), "AQID", true)]
    [InlineData(typeof(byte[]), "", true)]
    [InlineData(typeof(byte[]), "not base64!", false)]
    public void CanConvert_ReturnsWhetherTheBinderConvertsTheValue(
        Type type,
        string value,
        bool expected
    )
    {
        var canConvert = BoundTypeRules.CanConvert(type, value);

        Assert.Equal(expected, canConvert);
    }

    #endregion

    #region IsFixedCollection Tests

    [Theory]
    [InlineData(typeof(ImmutableArray<string>))]
    [InlineData(typeof(ImmutableDictionary<string, int>))]
    [InlineData(typeof(FrozenSet<string>))]
    [InlineData(typeof(ReadOnlyObservableCollection<string>))]
    public void IsFixedCollection_WhenCollectionRejectsAdd_ReturnsTrue(Type type)
    {
        var isFixed = BoundTypeRules.IsFixedCollection(type);

        Assert.True(isFixed);
    }

    [Theory]
    [InlineData(typeof(List<string>))]
    [InlineData(typeof(string[]))]
    [InlineData(typeof(Dictionary<string, int>))]
    [InlineData(typeof(IReadOnlyList<string>))]
    public void IsFixedCollection_WhenCollectionTakesAdd_ReturnsFalse(Type type)
    {
        var isFixed = BoundTypeRules.IsFixedCollection(type);

        Assert.False(isFixed);
    }

    #endregion

    #region CanConvertKey Tests

    [Theory]
    [InlineData(typeof(Dictionary<int, string>), "42")]
    [InlineData(typeof(IReadOnlyDictionary<long, string>), "42")]
    [InlineData(typeof(Dictionary<DayOfWeek, string>), "monday")]
    [InlineData(typeof(Dictionary<DayOfWeek, string>), "3")]
    [InlineData(typeof(Dictionary<string, int>), "anything")]
    [InlineData(typeof(Dictionary<Guid, int>), "anything")]
    [InlineData(typeof(List<string>), "anything")]
    public void CanConvertKey_WhenBinderTakesTheKey_ReturnsTrue(Type type, string key)
    {
        var canConvert = BoundTypeRules.CanConvertKey(type, key);

        Assert.True(canConvert);
    }

    [Theory]
    [InlineData(typeof(Dictionary<int, string>), "many")]
    [InlineData(typeof(Dictionary<int, string>), "4.2")]
    [InlineData(typeof(Dictionary<byte, string>), "300")]
    [InlineData(typeof(IDictionary<uint, string>), "-1")]
    [InlineData(typeof(IReadOnlyDictionary<long, string>), "many")]
    [InlineData(typeof(Dictionary<DayOfWeek, string>), "someday")]
    public void CanConvertKey_WhenBinderDropsTheKey_ReturnsFalse(Type type, string key)
    {
        var canConvert = BoundTypeRules.CanConvertKey(type, key);

        Assert.False(canConvert);
    }

    #endregion
}
