// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// A read-only configuration section that holds only the child keys of another section that name a parameter of the
/// constructor the configuration binder creates a type with. As the only element of a collection, the binder creates
/// the type from those keys alone and binds no other key.
/// </summary>
/// <param name="section">The section whose constructor keys this section holds.</param>
/// <param name="keys">The child keys of the section that name a constructor parameter.</param>
// See ADR-1020 decision 4.
internal class ConstructorKeysSection(
    IConfigurationSection section,
    IReadOnlyList<IConfigurationSection> keys
) : IConfigurationSection
{
    /// <summary>
    /// The message of the exception that setting a value throws.
    /// </summary>
    private const string ReadOnlyMessage = "A section of constructor keys is read-only.";

    /// <summary>
    /// Gets the token of a section that never changes.
    /// </summary>
    private static CancellationChangeToken NoChange { get; } = new(CancellationToken.None);

    /// <summary>
    /// Gets the section's key: the key of the section whose constructor keys it holds.
    /// </summary>
    public string Key { get; } = section.Key;

    /// <summary>
    /// Gets the section's full configuration path: the path of the section whose constructor keys it holds.
    /// </summary>
    public string Path { get; } = section.Path;

    /// <summary>
    /// Gets or sets the section's value: it holds none, so the binder binds its child keys, and it refuses to set one.
    /// </summary>
    /// <exception cref="NotSupportedException">A value is set: the section is read-only.</exception>
    public string? Value
    {
        get => null;
        set => throw new NotSupportedException(ReadOnlyMessage);
    }

    /// <summary>
    /// Gets the child keys that name a constructor parameter.
    /// </summary>
    private IReadOnlyList<IConfigurationSection> Keys { get; } = keys;

    /// <summary>
    /// Gets or sets the value of a child key: the value of a constructor key, and it refuses to set one.
    /// </summary>
    /// <param name="key">The child key, compared ignoring case.</param>
    /// <returns>The constructor key's value; <see langword="null" /> when the section holds no such key.</returns>
    /// <exception cref="NotSupportedException">A value is set: the section is read-only.</exception>
    public string? this[string key]
    {
        get
        {
            var child = GetSection(key);
            return child.Value;
        }
        set => throw new NotSupportedException(ReadOnlyMessage);
    }

    /// <summary>
    /// Gets the child keys of the section: the constructor keys alone.
    /// </summary>
    /// <returns>The constructor keys.</returns>
    public IEnumerable<IConfigurationSection> GetChildren() => Keys;

    /// <summary>
    /// Gets the token that signals a reload: the section never changes.
    /// </summary>
    /// <returns>A token that never signals.</returns>
    public IChangeToken GetReloadToken() => NoChange;

    /// <summary>
    /// Gets a child section by its key: a constructor key, or a section with no value and no child keys.
    /// </summary>
    /// <param name="key">The child key, compared ignoring case.</param>
    /// <returns>The constructor key's section, or an empty section below this one.</returns>
    public IConfigurationSection GetSection(string key)
    {
        foreach (var child in Keys)
        {
            if (string.Equals(child.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        var childPath = ConfigurationPath.Combine(Path, key);
        return new EmptyConfigurationSection(key, childPath, value: null);
    }
}
