// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace NCode.Registration;

/// <summary>
/// Provides various extension methods for <see cref="IServiceProvider"/>.
/// </summary>
/// <seealso href="/guides/require-another-library/"/>
[PublicAPI]
public static class ServiceProviderExtensions
{
    /// <summary>
    /// Provides extension methods for <see cref="IServiceProvider"/> to ask which libraries are registered.
    /// </summary>
    /// <param name="serviceProvider">The <see cref="IServiceProvider"/> to extend.</param>
    extension(IServiceProvider serviceProvider)
    {
        /// <summary>
        /// Determines whether the <typeparamref name="TMarker"/> registration marker is registered in the
        /// <see cref="IServiceProvider"/>: whether it resolves a non-keyed <see cref="IRegistrationMarker{TMarker}"/>
        /// service, as <c>AddRegistrationMarker</c> registers it. A keyed registration doesn't count.
        /// </summary>
        /// <typeparam name="TMarker">The type that discriminates the marker interface.</typeparam>
        /// <returns><c>true</c> if the marker is registered; otherwise, <c>false</c>.</returns>
        [PublicAPI]
        public bool IsRegistered<TMarker>()
            where TMarker : IRegistrationMarker<TMarker>, new()
        {
            ArgumentNullException.ThrowIfNull(serviceProvider);

            var marker = serviceProvider.GetService<IRegistrationMarker<TMarker>>();
            return marker is not null;
        }
    }
}
