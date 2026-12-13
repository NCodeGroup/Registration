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
}
