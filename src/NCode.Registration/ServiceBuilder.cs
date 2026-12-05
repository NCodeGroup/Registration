// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace NCode.Registration;

/// <summary>
/// Provides a default implementation of the <see cref="IServiceBuilder{TMarker}"/> abstraction.
/// </summary>
/// <typeparam name="TMarker">The type that discriminates the service builder.</typeparam>
[PublicAPI]
public sealed class ServiceBuilder<TMarker> : IServiceBuilder<TMarker>
    where TMarker : IRegistrationMarker<TMarker>, new()
{
    /// <inheritdoc/>
    public IServiceCollection ServiceCollection { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceBuilder{TMarker}"/> class and registers the
    /// <typeparamref name="TMarker"/> registration marker in the specified <see cref="IServiceCollection"/>.
    /// </summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection"/> that is used to configure services.</param>
    /// <exception cref="InvalidOperationException">
    /// The <typeparamref name="TMarker"/> registration marker is already registered.
    /// </exception>
    public ServiceBuilder(IServiceCollection serviceCollection)
        : this(serviceCollection, registerMarker: true) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceBuilder{TMarker}"/> class over the specified
    /// <see cref="IServiceCollection"/>, and registers the <typeparamref name="TMarker"/> registration marker only when
    /// <paramref name="registerMarker"/> is <c>true</c>.
    /// </summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection"/> that is used to configure services.</param>
    /// <param name="registerMarker">
    /// <c>true</c> to register the marker, which throws when it is already registered; <c>false</c> when the marker is
    /// already registered, as <c>GetOrAddBuilder</c> passes on every call after the first.
    /// </param>
    internal ServiceBuilder(IServiceCollection serviceCollection, bool registerMarker)
    {
        ArgumentNullException.ThrowIfNull(serviceCollection);

        ServiceCollection = serviceCollection;

        if (registerMarker)
        {
            serviceCollection.AddRegistrationMarker<TMarker>();
        }
    }

    /// <inheritdoc/>
    public IServiceBuilder<TNewMarker> NewBuilder<TNewMarker>()
        where TNewMarker : IRegistrationMarker<TNewMarker>, new()
    {
        return ServiceCollection.NewBuilder<TNewMarker>();
    }
}
