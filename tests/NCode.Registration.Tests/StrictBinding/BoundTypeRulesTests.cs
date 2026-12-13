// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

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
}
