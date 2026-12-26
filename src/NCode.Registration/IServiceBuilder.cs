// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace NCode.Registration;

/// <summary>
/// Provides the ability to configure services using the builder pattern.
/// </summary>
/// <seealso href="/guides/write-a-library-registration/"/>
[PublicAPI]
public interface IServiceBuilder
{
    /// <summary>
    /// Gets the <see cref="IServiceCollection"/> that is used to configure services.
    /// </summary>
    IServiceCollection ServiceCollection { get; }

    /// <summary>
    /// Creates a new <see cref="IServiceBuilder{TNewMarker}"/> over the same <see cref="IServiceCollection"/>,
    /// discriminated by the specified marker type.
    /// </summary>
    /// <typeparam name="TNewMarker">The type that discriminates the new service builder.</typeparam>
    /// <returns>The newly created <see cref="IServiceBuilder{TNewMarker}"/> instance.</returns>
    /// <exception cref="InvalidOperationException">
    /// The <typeparamref name="TNewMarker"/> registration marker is already registered.
    /// </exception>
    /// <remarks>
    /// The default body calls <c>NewBuilder</c> on <see cref="ServiceCollection"/>, so a builder that implements only
    /// <see cref="ServiceCollection"/>, such as a group builder that wraps another, needs no body of its own. A class
    /// that relies on the default exposes it only through the interface.
    /// </remarks>
    IServiceBuilder<TNewMarker> NewBuilder<TNewMarker>()
        where TNewMarker : IRegistrationMarker<TNewMarker>, new()
    {
        return ServiceCollection.NewBuilder<TNewMarker>();
    }
}

/// <summary>
/// Provides the ability to configure services using the builder pattern with a type discriminator.
/// </summary>
/// <typeparam name="TMarker">The type that discriminates the service builder.</typeparam>
/// <seealso href="/guides/require-another-library/"/>
[PublicAPI]
public interface IServiceBuilder<TMarker> : IServiceBuilder
    where TMarker : IRegistrationMarker<TMarker>, new()
{
    // nothing
}
