// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// A read-only configuration section with no child keys. As the only element of a collection, with an empty value, the
/// configuration binder binds it by creating the element with its constructor alone.
/// </summary>
/// <param name="key">The section's key.</param>
/// <param name="path">The section's full configuration path.</param>
/// <param name="value">The section's value: empty for an element, and null for a section below it.</param>
// See ADR-1018 decision 3.
internal class EmptyConfigurationSection(string key, string path, string? value)
    : IConfigurationSection
{
    /// <summary>
    /// The message of the exception that setting a value throws.
    /// </summary>
    private const string ReadOnlyMessage = "An empty configuration section is read-only.";

    /// <summary>
    /// Gets the token of a section that never changes.
    /// </summary>
    private static CancellationChangeToken NoChange { get; } = new(CancellationToken.None);

    /// <summary>
    /// Gets the section's key.
    /// </summary>
    public string Key { get; } = key;

    /// <summary>
    /// Gets the section's full configuration path.
    /// </summary>
    public string Path { get; } = path;

    /// <summary>
    /// Gets or sets the section's value: it refuses to set one.
    /// </summary>
    /// <exception cref="NotSupportedException">A value is set: the section is read-only.</exception>
    public string? Value
    {
        get;
        set => throw new NotSupportedException(ReadOnlyMessage);
    } = value;

    /// <summary>
    /// Gets or sets a value below the section: it holds none, and it refuses to set one.
    /// </summary>
    /// <param name="key">The configuration key below the section.</param>
    /// <returns><see langword="null" />, since the section has no child keys.</returns>
    /// <exception cref="NotSupportedException">A value is set: the section is read-only.</exception>
    public string? this[string key]
    {
        get => null;
        set => throw new NotSupportedException(ReadOnlyMessage);
    }

    /// <summary>
    /// Gets the child keys of the section: it has none.
    /// </summary>
    /// <returns>No sections.</returns>
    public IEnumerable<IConfigurationSection> GetChildren() => [];

    /// <summary>
    /// Gets the token that signals a reload: the section never changes.
    /// </summary>
    /// <returns>A token that never signals.</returns>
    public IChangeToken GetReloadToken() => NoChange;

    /// <summary>
    /// Gets a section below this one, which holds no value and has no child keys either.
    /// </summary>
    /// <param name="key">The key of the section below this one.</param>
    /// <returns>The section below this one.</returns>
    public IConfigurationSection GetSection(string key)
    {
        var childPath = ConfigurationPath.Combine(Path, key);
        return new EmptyConfigurationSection(key, childPath, value: null);
    }
}
