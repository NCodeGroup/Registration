// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace NCode.Registration;

/// <summary>
/// Provides the ability to configure services using the builder pattern.
/// </summary>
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
    IServiceBuilder<TNewMarker> NewBuilder<TNewMarker>()
        where TNewMarker : IRegistrationMarker<TNewMarker>, new();
}

/// <summary>
/// Provides the ability to configure services using the builder pattern with a type discriminator.
/// </summary>
/// <typeparam name="TMarker">The type that discriminates the service builder.</typeparam>
[PublicAPI]
public interface IServiceBuilder<TMarker> : IServiceBuilder
    where TMarker : IRegistrationMarker<TMarker>, new()
{
    // nothing
}
