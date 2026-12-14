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
    [InlineData(typeof(List<string>))]
    [InlineData(typeof(IList<string>))]
    [InlineData(typeof(Dictionary<string, int>))]
    [InlineData(typeof(BoundTypeRulesTests))]
    public void CanAddInPlace_WhenTypeIsMutableCollectionOrObject_ReturnsTrue(Type type)
    {
        var canAdd = BoundTypeRules.CanAddInPlace(type);

        Assert.True(canAdd);
    }

    [Theory]
    [InlineData(typeof(string[]))]
    [InlineData(typeof(IEnumerable<string>))]
    [InlineData(typeof(IReadOnlyList<string>))]
    [InlineData(typeof(IReadOnlyCollection<string>))]
    [InlineData(typeof(IReadOnlySet<string>))]
    [InlineData(typeof(IReadOnlyDictionary<string, int>))]
    public void CanAddInPlace_WhenTypeIsArrayOrReadOnlyInterface_ReturnsFalse(Type type)
    {
        var canAdd = BoundTypeRules.CanAddInPlace(type);

        Assert.False(canAdd);
    }

    #endregion

    #region IsCreatedWithParameterlessConstructor Tests

    [Theory]
    [InlineData(typeof(int))]
    [InlineData(typeof(int?))]
    [InlineData(typeof(BoundTypeRulesTests))]
    public void IsCreatedWithParameterlessConstructor_WhenTypeIsAValueTypeOrHasOne_ReturnsTrue(
        Type type
    )
    {
        var isCreated = BoundTypeRules.IsCreatedWithParameterlessConstructor(type);

        Assert.True(isCreated);
    }

    [Theory]
    [InlineData(typeof(IShape))]
    [InlineData(typeof(Type))]
    [InlineData(typeof(PointRecord))]
    [InlineData(typeof(Func<int>))]
    public void IsCreatedWithParameterlessConstructor_WhenTypeIsAbstractOrHasNone_ReturnsFalse(
        Type type
    )
    {
        var isCreated = BoundTypeRules.IsCreatedWithParameterlessConstructor(type);

        Assert.False(isCreated);
    }

    #endregion

    #region IsBoundFromValue Tests

    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(int))]
    [InlineData(typeof(int?))]
    [InlineData(typeof(object))]
    [InlineData(typeof(byte[]))]
    [InlineData(typeof(Uri))]
    [InlineData(typeof(DayOfWeek))]
    [InlineData(typeof(ConvertibleRecord))]
    public void IsBoundFromValue_WhenBinderConvertsAValueToType_ReturnsTrue(Type type)
    {
        var isBoundFromValue = BoundTypeRules.IsBoundFromValue(type);

        Assert.True(isBoundFromValue);
    }

    [Theory]
    [InlineData(typeof(string[]))]
    [InlineData(typeof(List<int>))]
    [InlineData(typeof(BoundTypeRulesTests))]
    public void IsBoundFromValue_WhenTypeIsBoundFromChildKeys_ReturnsFalse(Type type)
    {
        var isBoundFromValue = BoundTypeRules.IsBoundFromValue(type);

        Assert.False(isBoundFromValue);
    }

    #endregion

    #region CanConvert Tests

    [Theory]
    [InlineData(typeof(int), "42")]
    [InlineData(typeof(int?), "")]
    [InlineData(typeof(DayOfWeek), "monday")]
    [InlineData(typeof(object), "anything")]
    [InlineData(typeof(byte[]), "AQID")]
    [InlineData(typeof(byte[]), "")]
    public void CanConvert_WhenValueConvertsToType_ReturnsTrue(Type type, string value)
    {
        var canConvert = BoundTypeRules.CanConvert(type, value);

        Assert.True(canConvert);
    }

    [Theory]
    [InlineData(typeof(int), "many")]
    [InlineData(typeof(int), "")]
    [InlineData(typeof(int?), "many")]
    [InlineData(typeof(DayOfWeek), "someday")]
    [InlineData(typeof(byte[]), "not base64!")]
    public void CanConvert_WhenValueDoesNotConvertToType_ReturnsFalse(Type type, string value)
    {
        var canConvert = BoundTypeRules.CanConvert(type, value);

        Assert.False(canConvert);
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

    #region IsReadOnlyCollection Tests

    [Fact]
    public void IsReadOnlyCollection_WhenArrayIsHeldAsAList_ReturnsTrue()
    {
        int[] numbers = [1];

        var isReadOnly = BoundTypeRules.IsReadOnlyCollection(typeof(IList<int>), numbers);

        Assert.True(isReadOnly);
    }

    [Fact]
    public void IsReadOnlyCollection_WhenReadOnlyDictionaryIsHeldAsADictionary_ReturnsTrue()
    {
        var lookup = ReadOnlyDictionary<string, int>.Empty;

        var isReadOnly = BoundTypeRules.IsReadOnlyCollection(
            typeof(IDictionary<string, int>),
            lookup
        );

        Assert.True(isReadOnly);
    }

    [Fact]
    public void IsReadOnlyCollection_WhenListIsHeldAsAList_ReturnsFalse()
    {
        List<int> numbers = [1];

        var isReadOnly = BoundTypeRules.IsReadOnlyCollection(typeof(IList<int>), numbers);

        Assert.False(isReadOnly);
    }

    [Fact]
    public void IsReadOnlyCollection_WhenTypeIsNoCollection_ReturnsFalse()
    {
        var value = new object();

        var isReadOnly = BoundTypeRules.IsReadOnlyCollection(typeof(object), value);

        Assert.False(isReadOnly);
    }

    #endregion

    #region IsUnboundSet Tests

    [Theory]
    [InlineData(typeof(ISet<int>))]
    [InlineData(typeof(ISet<Guid>))]
    [InlineData(typeof(IReadOnlySet<int>))]
    public void IsUnboundSet_WhenSetInterfaceHoldsNeitherStringsNorEnums_ReturnsTrue(Type type)
    {
        var isUnbound = BoundTypeRules.IsUnboundSet(type);

        Assert.True(isUnbound);
    }

    [Theory]
    [InlineData(typeof(ISet<string>))]
    [InlineData(typeof(IReadOnlySet<DayOfWeek>))]
    [InlineData(typeof(HashSet<int>))]
    [InlineData(typeof(List<int>))]
    [InlineData(typeof(int))]
    public void IsUnboundSet_WhenBinderBindsTheSetOrTypeIsNoSetInterface_ReturnsFalse(Type type)
    {
        var isUnbound = BoundTypeRules.IsUnboundSet(type);

        Assert.False(isUnbound);
    }

    #endregion

    #region TryConvertKey Tests

    [Theory]
    [InlineData(typeof(Dictionary<int, string>), "42")]
    [InlineData(typeof(IReadOnlyDictionary<long, string>), "42")]
    [InlineData(typeof(Dictionary<DayOfWeek, string>), "monday")]
    [InlineData(typeof(Dictionary<DayOfWeek, string>), "3")]
    [InlineData(typeof(Dictionary<string, int>), "anything")]
    [InlineData(typeof(List<string>), "anything")]
    public void TryConvertKey_WhenBinderTakesTheKey_ReturnsTrue(Type type, string key)
    {
        var converts = BoundTypeRules.TryConvertKey(type, key, out _);

        Assert.True(converts);
    }

    [Theory]
    [InlineData(typeof(Dictionary<int, string>), "many")]
    [InlineData(typeof(Dictionary<int, string>), "4.2")]
    [InlineData(typeof(Dictionary<byte, string>), "300")]
    [InlineData(typeof(IDictionary<uint, string>), "-1")]
    [InlineData(typeof(IReadOnlyDictionary<long, string>), "many")]
    [InlineData(typeof(Dictionary<DayOfWeek, string>), "someday")]
    [InlineData(typeof(Dictionary<Guid, int>), "6f9619ff-8b86-d011-b42d-00c04fc964ff")]
    public void TryConvertKey_WhenBinderDropsTheKey_ReturnsFalse(Type type, string key)
    {
        var converts = BoundTypeRules.TryConvertKey(type, key, out _);

        Assert.False(converts);
    }

    [Theory]
    [InlineData(typeof(Dictionary<string, int>), "Name", "Name")]
    [InlineData(typeof(Dictionary<DayOfWeek, string>), "monday", DayOfWeek.Monday)]
    [InlineData(typeof(Dictionary<DayOfWeek, string>), "3", DayOfWeek.Wednesday)]
    [InlineData(typeof(Dictionary<int, string>), "42", 42)]
    [InlineData(typeof(IReadOnlyDictionary<long, string>), "42", 42L)]
    public void TryConvertKey_WhenBinderTakesADictionaryKey_ReturnsTheKeyItLooksUp(
        Type type,
        string key,
        object expected
    )
    {
        // Only the key is asserted here; the tests above assert the result.
        _ = BoundTypeRules.TryConvertKey(type, key, out var convertedKey);

        Assert.Equal(expected, convertedKey);
    }

    [Theory]
    [InlineData(typeof(List<string>), "anything")]
    [InlineData(typeof(Dictionary<int, string>), "many")]
    public void TryConvertKey_WhenTypeIsNotADictionaryOrKeyIsDropped_ReturnsNoKey(
        Type type,
        string key
    )
    {
        // Only the key is asserted here; the tests above assert the result.
        _ = BoundTypeRules.TryConvertKey(type, key, out var convertedKey);

        Assert.Null(convertedKey);
    }

    #endregion

    #region FindDictionaryInterface Tests

    [Theory]
    [InlineData(typeof(Dictionary<string, int>))]
    [InlineData(typeof(IDictionary<string, int>))]
    [InlineData(typeof(ImmutableDictionary<string, int>))]
    public void FindDictionaryInterface_WhenTypeIsADictionary_ReturnsTheInterface(Type type)
    {
        var found = BoundTypeRules.FindDictionaryInterface(type);

        Assert.Equal(typeof(IDictionary<string, int>), found);
    }

    [Theory]
    [InlineData(typeof(IReadOnlyDictionary<string, int>))]
    [InlineData(typeof(List<int>))]
    public void FindDictionaryInterface_WhenTypeDoesNotImplementIt_ReturnsNull(Type type)
    {
        var found = BoundTypeRules.FindDictionaryInterface(type);

        Assert.Null(found);
    }

    #endregion

    #region IsReadOnlyDictionaryInterface Tests

    [Fact]
    public void IsReadOnlyDictionaryInterface_WhenTypeIsTheInterface_ReturnsTrue()
    {
        var isReadOnly = BoundTypeRules.IsReadOnlyDictionaryInterface(
            typeof(IReadOnlyDictionary<string, int>)
        );

        Assert.True(isReadOnly);
    }

    [Theory]
    [InlineData(typeof(Dictionary<string, int>))]
    [InlineData(typeof(IDictionary<string, int>))]
    [InlineData(typeof(ReadOnlyDictionary<string, int>))]
    public void IsReadOnlyDictionaryInterface_WhenTypeIsAnotherType_ReturnsFalse(Type type)
    {
        var isReadOnly = BoundTypeRules.IsReadOnlyDictionaryInterface(type);

        Assert.False(isReadOnly);
    }

    #endregion
}
