// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using JetBrains.Annotations;
using Microsoft.Extensions.Configuration;
using NCode.Registration.StrictBinding;

namespace NCode.Registration;

/// <summary>
/// Binds configuration strictly, so a key that maps to nothing stops the host from starting instead of being silently
/// ignored. A misspelled or misplaced key otherwise looks exactly like an absent one: the host starts on its defaults
/// and the operator has no signal that their setting never took effect.
/// </summary>
/// <seealso href="/guides/bind-configuration-strictly/"/>
// See ADR-1005, ADR-1013, ADR-1016, ADR-1017, ADR-1018, ADR-1020, ADR-1021, ADR-1022 and ADR-1023.
[PublicAPI]
public static class StrictConfigurationBindingExtensions
{
    /// <param name="section">The <see cref="IConfigurationSection"/> to bind.</param>
    extension(IConfigurationSection section)
    {
        /// <summary>
        /// Binds this section onto <paramref name="instance"/>, failing with every key at any depth that the bound
        /// type can't take, each named by its full configuration path, so that no key is dropped silently. Each
        /// element of a list, array, set or dictionary is bound alone first, since the binder leaves out an element
        /// that it can't bind, and so is each property that holds no value and whose type the binder can refuse to
        /// create. A list, set or dictionary is bound as its property's type, and a key under one that a property
        /// holds and that can't be added to, such as an array that an <c>IList&lt;T&gt;</c> property holds, is
        /// reported, since the binder drops it. The keys under any other object that a property holds, and under a
        /// value that a dictionary already holds under a configured key, bind to that object's own properties,
        /// whatever the property's type, since the binder never calls its constructor. An absent section binds
        /// nothing.
        /// </summary>
        /// <param name="instance">The object to bind the section onto.</param>
        /// <exception cref="InvalidOperationException">
        /// The section contains a key that maps to no property, a value that cannot be converted to its property's
        /// type, a value where its property's type is bound from child keys, child keys beside a value that its
        /// property's type is converted from, a value for a property with no setter, child keys for a property with
        /// no setter that holds no object or whose type is a value type, a key of a collection that the binder adds
        /// no key to, keys under a value that a dictionary holds and that can't be copied to check them, or a
        /// property, or an element of a list, array, set or dictionary, whose type can't be created from
        /// configuration. The message lists each such key by its full configuration path with the reason, and never its
        /// value. This exception has no inner exception, so no configuration value reaches its
        /// <see cref="Exception.ToString"/>. The instance's state after the exception is unspecified. A parameterless
        /// constructor of a property's or an element's type that throws instead raises the binder's own exception,
        /// which names the type and no value, around a <see cref="TargetInvocationException"/> that holds the
        /// constructor's exception.
        /// </exception>
        /// <exception cref="TargetInvocationException">
        /// A getter, a setter, or a constructor with parameters, of a property, of an element or of a value that a
        /// dictionary holds, or a dictionary's <c>TryGetValue</c>, threw; the exception it threw is this exception's
        /// inner exception.
        /// </exception>
        [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
        [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
        public void BindStrictly(object instance)
        {
            ArgumentNullException.ThrowIfNull(section);
            ArgumentNullException.ThrowIfNull(instance);

            var instanceType = instance.GetType();
            var mismatches = ConfigurationMismatchFinder.Find(section, instance);
            if (mismatches.Count == 0)
            {
                section.Bind(instance);
                return;
            }

            // A section with a mismatch never reaches the binder, whose exception would quote the value.
            var message = ConfigurationMismatchMessage.Format(
                section.Path,
                instanceType,
                mismatches
            );
            throw new InvalidOperationException(message);
        }

        /// <summary>
        /// Fails when this section has a child whose key is not in <paramref name="allowedKeys"/>, so a section shared
        /// by several options types can reject a key that none of them takes. Keys compare ignoring case.
        /// </summary>
        /// <param name="allowedKeys">The child keys that the options types bound from this section take.</param>
        /// <exception cref="InvalidOperationException">
        /// The section has a child that isn't allowed. The message lists each such child by its full configuration
        /// path and never its value, and the exception has no inner exception.
        /// </exception>
        public void ThrowOnUnknownChildren(IEnumerable<string> allowedKeys)
        {
            ArgumentNullException.ThrowIfNull(section);
            ArgumentNullException.ThrowIfNull(allowedKeys);

            var allowed = allowedKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var children = section.GetChildren();
            var unknownPaths = children
                .Where(child => !allowed.Contains(child.Key))
                .Select(child => child.Path)
                .ToList();
            if (unknownPaths.Count == 0)
            {
                return;
            }

            var message = ConfigurationMismatchMessage.FormatUnknownChildren(
                section.Path,
                unknownPaths
            );
            throw new InvalidOperationException(message);
        }
    }
}
