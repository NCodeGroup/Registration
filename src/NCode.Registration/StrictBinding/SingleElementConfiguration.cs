// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// A configuration whose only child is one element of a collection, so the configuration binder binds that element
/// alone, as it binds each element of a list, array, set or dictionary.
/// </summary>
/// <param name="element">The configuration section of the element.</param>
// See ADR-1016 decision 5.
internal class SingleElementConfiguration(IConfigurationSection element) : IConfiguration
{
    /// <summary>
    /// Gets the configuration section of the element.
    /// </summary>
    public IConfigurationSection Element { get; } = element;

    /// <summary>
    /// Gets or sets a value of this configuration: it holds none, and it refuses to set one.
    /// </summary>
    /// <param name="key">The configuration key.</param>
    /// <returns><see langword="null" />, since this configuration holds only the element's section.</returns>
    /// <exception cref="NotSupportedException">A value is set: this configuration is read-only.</exception>
    public string? this[string key]
    {
        get => null;
        set =>
            throw new NotSupportedException("The configuration of a single element is read-only.");
    }

    /// <summary>
    /// Gets the children of this configuration: the element's section alone.
    /// </summary>
    /// <returns>The element's section.</returns>
    public IEnumerable<IConfigurationSection> GetChildren() => [Element];

    /// <summary>
    /// Gets the token that signals a reload of the configuration the element belongs to.
    /// </summary>
    /// <returns>The element's reload token.</returns>
    public IChangeToken GetReloadToken() => Element.GetReloadToken();

    /// <summary>
    /// Gets the element's section by its key.
    /// </summary>
    /// <param name="key">The element's key, compared ignoring case.</param>
    /// <returns>The element's section.</returns>
    /// <exception cref="NotSupportedException">The key isn't the element's: this configuration has no other child.</exception>
    public IConfigurationSection GetSection(string key)
    {
        if (string.Equals(key, Element.Key, StringComparison.OrdinalIgnoreCase))
        {
            return Element;
        }

        throw new NotSupportedException(
            "The configuration of a single element has no other child."
        );
    }
}
